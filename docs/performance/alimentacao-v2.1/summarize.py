"""Consolida artefatos locais, sem conectar ao banco ou aos provedores."""
from __future__ import annotations

import argparse
import csv
import json
import math
import statistics
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--results", type=Path, default=ROOT / "results",
                    help="Pasta results local ou extraida do pacote externo de evidencias.")
RESULTS = parser.parse_args().results.resolve()
if not RESULTS.is_dir():
    parser.error("Resultados brutos ausentes. Extraia o ZIP de evidencias fora do Git e use --results <pasta>/results, ou execute run-benchmark.ps1.")
NS = {"s": "http://schemas.microsoft.com/sqlserver/2004/07/showplan"}


def artifact_path(path):
    # Referencias estaveis ao pacote, mesmo quando os dados estao fora do checkout.
    return (Path("results") / path.relative_to(RESULTS)).as_posix()


def median(values):
    return statistics.median(values)


def reduction(before, after):
    return round((before - after) * 100 / before, 2) if before else None


def write_csv(path, rows):
    if not rows:
        return
    with path.open("w", newline="", encoding="utf-8-sig") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


summary = []
queries = []
plans = []
for directory in sorted(RESULTS.iterdir()):
    file = directory / "measurements.json"
    if not directory.is_dir() or not file.exists():
        continue
    data = json.loads(file.read_text(encoding="utf-8-sig"))
    groups = {}
    for sample in data:
        key = (sample["Version"], sample["Foods"], sample["Scenario"], sample["Concurrency"], sample["Cache"])
        groups.setdefault(key, []).append(sample)
    for (version, foods, scenario, concurrency, cache), samples in groups.items():
        row = dict(version=version, foods=foods, scenario=scenario, concurrency=concurrency,
                   cache=cache, requests=len(samples), rounds=len(samples) // max(concurrency, 1))
        for key in ("ElapsedMs", "LogicalReads", "PhysicalReads", "ReadAheadReads", "SqlCpuMs", "SqlElapsedMs",
                    "ReturnedRows", "SqlValueBytes", "ResponseBytes"):
            row[key] = round(median(s[key] for s in samples), 3)
        row["commands"] = median(len(s["Commands"]) for s in samples)
        # Task.WhenAll publica um lote inteiro de cada vez. CPU/memoria sao do processo POR LOTE,
        # copiados nas N amostras daquele lote; nunca somar as N copias.
        row["ProcessCpuMsBatch"] = round(median(s["ProcessCpuMsBatch"] for s in samples[::max(concurrency, 1)]), 3)
        row["AllocatedBytesBatch"] = median(s["AllocatedBytesBatch"] for s in samples[::max(concurrency, 1)])
        elapsed = sorted(s["ElapsedMs"] for s in samples)
        row["p95_ms"] = round(elapsed[math.ceil(len(elapsed) * .95) - 1], 3) if row["rounds"] >= 30 else ""
        summary.append(row)
    # Uma chamada representativa de cada cenario; as formas SQL iguais continuam ligadas a cada uso.
    first = {}
    for sample in data:
        first.setdefault(sample["Scenario"], sample)
    for scenario, sample in first.items():
        for index, command in enumerate(sample["Commands"], 1):
            stem = scenario + "-" + command["Hash"]
            sql = directory / "queries" / (stem + ".sql")
            actual = sorted(sql.parent.glob(stem + "-*.actual.sqlplan"))
            queries.append(dict(version=sample["Version"], foods=sample["Foods"], scenario=scenario,
                                command=index, hash=command["Hash"], read_only=command["ReadOnly"],
                                sql=artifact_path(sql), actual_plans=len(actual)))
    for plan in sorted((directory / "queries").glob("*.actual.sqlplan")):
        root = ET.parse(plan)
        for statement in root.findall(".//s:StmtSimple", NS):
            qp = statement.find("./s:QueryPlan", NS)
            if qp is None:
                continue
            qt = qp.find("./s:QueryTimeStats", NS)
            memory = qp.find("./s:MemoryGrantInfo", NS)
            for op in qp.findall(".//s:RelOp", NS):
                counters = op.findall("./s:RunTimeInformation/s:RunTimeCountersPerThread", NS)
                objects = op.findall("./*/s:Object", NS)
                spills = op.findall("./s:Warnings/s:SpillToTempDb", NS)
                plans.append(dict(file=artifact_path(plan),
                                  statement_id=statement.get("StatementId"), node=op.get("NodeId"),
                                  physical_op=op.get("PhysicalOp"), logical_op=op.get("LogicalOp"),
                                  objects=";".join(o.get("Table", "") + ":" + o.get("Index", "") for o in objects),
                                  estimate_rows=float(op.get("EstimateRows", 0)),
                                  actual_rows=sum(float(c.get("ActualRows", 0)) for c in counters),
                                  actual_rows_read=sum(float(c.get("ActualRowsRead", 0)) for c in counters),
                                  executions=sum(int(c.get("ActualExecutions", 0)) for c in counters),
                                  logical_reads=sum(int(c.get("ActualLogicalReads", 0)) for c in counters),
                                  physical_reads=sum(int(c.get("ActualPhysicalReads", 0)) for c in counters),
                                  spills=len(spills), statement_cpu_ms=qt.get("CpuTime") if qt is not None else "",
                                  statement_elapsed_ms=qt.get("ElapsedTime") if qt is not None else "",
                                  granted_memory_kb=memory.get("GrantedMemory") if memory is not None else ""))

write_csv(ROOT / "summary.csv", summary)
write_csv(ROOT / "queries.csv", queries)
write_csv(ROOT / "plan-operators.csv", plans)
comparisons = []
for old in summary:
    if old["version"] != "2.0" or old["cache"] not in ("warm", "cold-sql-single"):
        continue
    new = next((r for r in summary if r["version"] == "2.1" and all(r[k] == old[k]
               for k in ("foods", "scenario", "concurrency", "cache"))), None)
    if new is None:
        continue
    row = {k: old[k] for k in ("foods", "scenario", "concurrency", "cache")}
    for key in ("ElapsedMs", "LogicalReads", "commands", "ReturnedRows", "SqlValueBytes", "ResponseBytes", "ProcessCpuMsBatch", "AllocatedBytesBatch"):
        row[key + "_v20"] = old[key]
        row[key + "_v21"] = new[key]
        row[key + "_reduction_pct"] = reduction(old[key], new[key])
    comparisons.append(row)
write_csv(ROOT / "comparison.csv", comparisons)

lines = ["# Resultados gerados", "", "Execute `python summarize.py` para regenerar. Metodologia e limites estão no README.", "",
         "Percentual positivo significa redução; valores negativos são regressões observadas.", ""]
for foods in (5869, 100000):
    formatted_foods = f"{foods:,}".replace(",", ".")
    lines += [f"## {formatted_foods} alimentos — cache aquecida, uma requisição", "",
              "| Cenário | V2 ms | V2.1 ms | Redução | Leituras V2 → V2.1 | Comandos V2 → V2.1 |", "|---|---:|---:|---:|---:|---:|"]
    for row in comparisons:
        if row["foods"] != foods or row["concurrency"] != 1 or row["cache"] != "warm":
            continue
        lines.append(f"| {row['scenario']} | {row['ElapsedMs_v20']:.2f} | {row['ElapsedMs_v21']:.2f} | {row['ElapsedMs_reduction_pct']:.2f}% | "
                     f"{row['LogicalReads_v20']:.0f} → {row['LogicalReads_v21']:.0f} | {row['commands_v20']:.0f} → {row['commands_v21']:.0f} |")
    lines += [""]
lines += ["## Concorrência: cinco requisições simultâneas", "", "Medianas por requisição. CPU e memória por lote estão no CSV.", "",
          "| Alimentos | Cenário | V2 ms | V2.1 ms | Redução |", "|---:|---|---:|---:|---:|"]
for row in comparisons:
    if row["concurrency"] == 5 and row["cache"] == "warm":
        lines.append(f"| {row['foods']} | {row['scenario']} | {row['ElapsedMs_v20']:.2f} | {row['ElapsedMs_v21']:.2f} | {row['ElapsedMs_reduction_pct']:.2f}% |")
lines += ["", "## Captura funcional de consultas", "", "Uma execução determinística por versão/base; serve como inventário, sem inferência estatística de latência.", "",
          "| Versão/base | Operação | Comandos | Linhas SQL lidas | Leituras lógicas |", "|---|---|---:|---:|---:|"]
for row in summary:
    if row["cache"] == "functional":
        lines.append(f"| {row['version']} / {row['foods']} | {row['scenario']} | {row['commands']:.0f} | {row['ReturnedRows']:.0f} | {row['LogicalReads']:.0f} |")
(ROOT / "RESULTADOS.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
print(f"Consolidado: {len(summary)} grupos, {len(queries)} comandos representativos e {len(plans)} operadores de planos reais.")

SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
IF DB_NAME() NOT IN (N'movemind_bench_v2',N'movemind_bench_v21') THROW 51090, 'Banco de benchmark obrigatorio', 1;
DECLARE @count int=(SELECT COUNT(*) FROM Alimento), @fonte int=(SELECT Id FROM Fonte WHERE Codigo=N'TBCA');
IF @count>100000 THROW 51090, 'Fixture maior que o esperado', 1;
DECLARE @lote int=(SELECT TOP(1) Id FROM ImportacaoLote WHERE FonteId=@fonte ORDER BY Id);
DECLARE @inicial int=(SELECT ISNULL(MAX(Id),0) FROM Alimento);
BEGIN TRAN;
-- O dataset publico nao informa acucares TOTAIS. Apenas a fixture sintetica ganha este componente.
IF NOT EXISTS (SELECT 1 FROM Nutriente WHERE Codigo=N'TBCA_ACUCARES_G')
 INSERT Nutriente(Codigo,Nome,UnidadePadrao,Ativo) VALUES(N'TBCA_ACUCARES_G',N'Acucares totais',N'g',1);
IF NOT EXISTS (SELECT 1 FROM NutrienteFonte WHERE FonteId=@fonte AND CodigoExterno=N'TBCA_ACUCARES_G')
 INSERT NutrienteFonte(NutrienteId,FonteId,ImportacaoLoteId,CodigoExterno,NomeOriginal,UnidadeOrigem,PayloadBruto,HashOrigem,Ativo)
 SELECT Id,@fonte,@lote,N'TBCA_ACUCARES_G',N'Acucares totais (fixture sintetica)',N'g',N'{"fixture":"synthetic"}',N'benchmark-total-sugar-v1',1
 FROM Nutriente WHERE Codigo=N'TBCA_ACUCARES_G';
;WITH numeros AS (SELECT TOP(100000-@count) ROW_NUMBER() OVER(ORDER BY a.object_id,b.object_id) n
 FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT Alimento(Nome,Descricao,Categoria,Ativo)
SELECT CASE n%12 WHEN 0 THEN N'Arroz' WHEN 1 THEN N'Feijao' WHEN 2 THEN N'Frango' WHEN 3 THEN N'Pao'
 WHEN 4 THEN N'Tomate' WHEN 5 THEN N'Ovo' WHEN 6 THEN N'Mandioca' WHEN 7 THEN N'Abacate' WHEN 8 THEN N'Batata'
 WHEN 9 THEN N'Carne' WHEN 10 THEN N'Torta' ELSE N'Milho' END,
 CONCAT(N'Preparacao sintetica publica ',n,N', cozido, com oleo, sem sal'),N'Fixture sintetica',1 FROM numeros ORDER BY n;
INSERT AlimentoFonte(AlimentoId,FonteId,ImportacaoLoteId,CodigoExterno,NomeOriginal,PayloadBruto,HashOrigem,Ativo)
 SELECT Id,@fonte,@lote,CONCAT(N'SYN_',Id),Nome,N'{}',CONCAT(N'synthetic-',Id),1 FROM Alimento WHERE Id>@inicial;
INSERT AlimentoNutriente(AlimentoId,NutrienteId,FontePrincipalId,ImportacaoLoteId,AlimentoFonteId,NutrienteFonteId,
 QuantidadePor100g,PorcaoDescricao,PossuiTrace,AtualizadoEm,Ativo)
SELECT a.Id,nf.NutrienteId,@fonte,@lote,af.Id,nf.Id,
 CASE n.Codigo WHEN 'TBCA_ENERGIA_KCAL' THEN 150 WHEN 'TBCA_SODIO_MG' THEN 100 WHEN 'TBCA_FIBRAS_G' THEN 3
 WHEN 'TBCA_GORDURAS_G' THEN 5 WHEN 'TBCA_ACUCARES_G' THEN 2 WHEN 'TBCA_PROTEINAS_G' THEN 10 ELSE 15 END,
 N'por 100 g',0,SYSUTCDATETIME(),1
FROM Alimento a JOIN AlimentoFonte af ON af.AlimentoId=a.Id AND af.FonteId=@fonte
CROSS JOIN Nutriente n JOIN NutrienteFonte nf ON nf.NutrienteId=n.Id AND nf.FonteId=@fonte AND nf.Ativo=1
WHERE a.Id>@inicial AND n.Codigo IN('TBCA_ENERGIA_KCAL','TBCA_CARBOIDRATO_DISPONIVEL_G','TBCA_PROTEINAS_G',
 'TBCA_GORDURAS_G','TBCA_FIBRAS_G','TBCA_SODIO_MG','TBCA_ACUCARES_G');
INSERT AlimentoNutriente(AlimentoId,NutrienteId,FontePrincipalId,ImportacaoLoteId,AlimentoFonteId,NutrienteFonteId,
 QuantidadePor100g,PorcaoDescricao,PossuiTrace,AtualizadoEm,Ativo)
 SELECT af.AlimentoId,n.Id,@fonte,@lote,af.Id,nf.Id,2,N'por 100 g',0,SYSUTCDATETIME(),1
 FROM AlimentoFonte af CROSS JOIN Nutriente n JOIN NutrienteFonte nf ON nf.NutrienteId=n.Id AND nf.FonteId=@fonte
 WHERE af.CodigoExterno LIKE N'SYN[_]%' AND n.Codigo=N'TBCA_ACUCARES_G'
 AND NOT EXISTS (SELECT 1 FROM AlimentoNutriente an WHERE an.AlimentoId=af.AlimentoId AND an.NutrienteId=n.Id);
COMMIT;
UPDATE STATISTICS Alimento WITH FULLSCAN;
UPDATE STATISTICS AlimentoFonte WITH FULLSCAN;
UPDATE STATISTICS AlimentoNutriente WITH FULLSCAN;
UPDATE STATISTICS Nutriente WITH FULLSCAN;
UPDATE STATISTICS NutrienteFonte WITH FULLSCAN;

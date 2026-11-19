import { API_BASE_URL } from "../config.js";
import { ApiClient } from "../core/api-client.js";
import { RequestHistory } from "../core/history.js";
import { Session } from "../core/session.js";
import { OperationReceipts } from "../core/receipts.js";
import { PlaygroundShell } from "../shared/shell.js";
import { NutricaoApi } from "./api.js";
import { NutricaoModule } from "./module.js";

const history = new RequestHistory();
const client = new ApiClient(history, API_BASE_URL);
const session = new Session(client, history);
const module = new NutricaoModule(new NutricaoApi(client), session, new OperationReceipts());
const shell = new PlaygroundShell({ client, session, history, module });
module.attach(shell);

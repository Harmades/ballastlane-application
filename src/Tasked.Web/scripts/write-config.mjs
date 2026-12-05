// TR-F08: writes the runtime configuration from the environment Aspire provides (WithReference(api)).
import { writeFileSync } from 'node:fs';

const env = process.env;
const apiBaseUrl =
  env.services__api__https__0 ?? env.services__api__http__0 ?? env.API_HTTPS ?? env.API_HTTP ?? 'https://localhost:7204';

writeFileSync(new URL('../public/config.json', import.meta.url), JSON.stringify({ apiBaseUrl }, null, 2) + '\n');
console.log(`config.json: apiBaseUrl=${apiBaseUrl}`);

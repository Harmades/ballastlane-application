// Starts the dev server on the port Aspire assigns (PORT), or 4200 when run on its own.
import { spawn } from 'node:child_process';

const port = process.env.PORT ?? '4200';
const child = spawn('npx', ['ng', 'serve', '--port', port, '--host', 'localhost'], { stdio: 'inherit', shell: true });
child.on('exit', (code) => process.exit(code ?? 0));
for (const signal of ['SIGINT', 'SIGTERM']) {
  process.on(signal, () => child.kill(signal));
}

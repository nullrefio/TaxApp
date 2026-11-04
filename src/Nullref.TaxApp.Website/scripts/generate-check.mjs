// Compares the live API contract with the committed swagger.json. The generated client in src/app/api is made from
// that file with `npm run generate`, and nobody edits it by hand. Until swagger.json is committed this check fails
// on purpose, so a missing contract is noticed rather than skipped.
import { existsSync, readFileSync } from 'node:fs';

const committedPath = new URL('../swagger.json', import.meta.url);
if (!existsSync(committedPath)) {
  console.error('swagger.json is not committed yet. Start the API, run `npm run generate`, and commit swagger.json and src/app/api.');
  process.exit(1);
}

const url = process.env.TAXAPP_SWAGGER_URL ?? 'http://localhost:5290/swagger/v1/swagger.json';
const live = await fetch(url).then((r) => r.text());
const norm = (text) => JSON.stringify(JSON.parse(text));
if (norm(live) !== norm(readFileSync(committedPath, 'utf8'))) {
  console.error('The API contract has changed. Run `npm run generate` and commit swagger.json and src/app/api.');
  process.exit(1);
}
console.log('API contract matches the committed swagger.json.');

import { defineConfig } from '@playwright/test';

// Same port as `ng serve` in package.json and angular.json, and the origin in the API's Cors:AllowedOrigins.
const port = Number(process.env.TAXAPP_WEB_PORT ?? 4217);

export default defineConfig({
  testDir: './e2e',
  use: { baseURL: `http://localhost:${port}` },
  webServer: { command: 'npm start', url: `http://localhost:${port}`, reuseExistingServer: true },
});

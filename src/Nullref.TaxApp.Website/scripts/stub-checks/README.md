# Stub-API browser checks

Headless Chromium drives the built site (`dist/browser`, run `npx ng build` first) against a stub API that lives in each script. They are not the real API.

- `w2-flow.js`: adds two W-2s, checks the list, the "another W-2?" question, the "anything else?" question and the estimate bar.
- `w2-replica.js`: before the account, uploads a W-2, checks the replica page (SSN stars, edit a box, blank form refused), saves to the session, signs up and sees the claimed W-2 offered.
- `w2-photo.js`: draws a W-2 in the browser, uploads it as a photo, and checks the on-phone reader fills boxes 1 to 6 and the EIN, sends nothing to the API and never shows the SSN. Needs `npm run build` first (the reader files are in `dist/browser/ocr`).
- `fit-and-household.js`: the eight fit questions (including the stop screen), then the household screens with one dependent.

Run from the website folder: `node scripts/stub-checks/w2-flow.js` (needs `playwright`; set `E2E_CHROMIUM_PATH` to a Chromium binary if the one Playwright expects is not installed). Screenshots go to `/tmp`.

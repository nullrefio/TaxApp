# UX research: competitor layout and plain-language rules (logged 2026-11-05)

Audience: the lowest-educated, least tax-literate filers. Factory and Walmart-type workers. Many have more than one W-2 in a year because they change jobs. Mostly on phones.

## How the competitors look (landing pages seen live in Chrome, 2026-11-05)

- FreeTaxUSA: white page, one huge headline ("Free federal return for everyone"), one blue button ("Start 2025 return"), price line under it (Federal $0, State $15.99). Almost no text above the fold. This is the model to copy.
- Cash App Taxes: big plain headline ("File your federal and state taxes for free"), one pill button, a phone mockup showing a refund estimate. Needs a Cash App account.
- TurboTax: busy. Promotes appointments with tax experts and offices, menus, search, cookie banner. Hard to find the one button.
- H&R Block: leads with a loan ad and an appointment button, chat bubble, feedback tab. Filing online is not the first thing you see.
- Not seen: the question screens inside each product. They need an account, which we did not create. Chrome froze twice, so the browser walk-through stopped. Do a hands-on pass with the owner's own test accounts if wanted.

Takeaway: the simplest sites show one headline, one button, one price. The big brands sell other things on the same screen. We should look like FreeTaxUSA, with even less.

## What the IRS Direct File research says (open-source design docs)

- Designed for mobile first. Simple patterns, short content.
- Plain language is the main tool for lower-literacy users. 52% of US adults read below a 7th grade level.
- One topic per screen, with easy questions first and hard ones later. Ask narrow questions instead of one big one.
- Explain with short "bites": a line of help under the question, a pop-up for more, a link only if needed. Put the help before the input.
- Show the math with the person's real numbers.
- Review screens let people check answers by section.
- Many people cannot finish in one session: save as you go.
- Fear of mistakes is the baseline. People quit when confidence drops, especially when an error message does not say how to fix it.
- Clean, modern design builds trust. An old-looking page makes people doubt it is real.
- People with several jobs have more forms to collect and worry about keeping records in order.
- Help that matches their own situation reassures them. Otherwise they go to forums.
- Lower-income filers want: step-by-step, a running refund estimate, a way to reach a person, no surprise state fee.

## Writing rules to follow (from the Direct File content guide)

- Short, common words. Short sentences. Write as if you have half the space.
- Say "you" and "we". Use contractions. No exclamation points. No marketing talk.
- Plain word first, official term second ("Wages from your job (Box 1)").
- Lead with the "if". Positive phrasing. No double negatives. Active voice.
- Answer options are specific ("No, I only had one job"), not bare Yes/No when that is unclear.
- Questions for one task, statements for multi-field screens ("Tell us about you").
- Buttons start with a verb: "Save and continue" where information was entered, "Continue" otherwise.
- Errors: say what is wrong, why, and how to fix it. Do not blame. Avoid "please", "unfortunately", "sorry", "you must".
- Bad news: say the facts plainly, then what to do next.
- Write "Form W-2". Spell out SSN once. Spell out dollar amounts with cents only where needed.
- Do not center body text.
- Sentence case everywhere.

## Design rules for this product

1. One question or one small group per screen. Big text, big buttons, one main button.
2. Show progress ("Step 2 of 6") and let people leave and come back.
3. Start with a W-2 photo or PDF upload, or typing the 5 boxes we need. Hide the rest.
4. Multiple W-2s: after each W-2, ask "Did you have another W-2 in 2025?" with two big buttons. Do not make people find an "Add a W-2" button. Show a running list with employer and wages. Say plainly that changing jobs means more than one W-2, and that every one must be added.
5. Show only the boxes we use. Say where to find each on the paper form, with a small picture of the W-2 with the box highlighted.
6. Box 12 and Box 13 only when the W-2 has something there; ask "Is there a letter in Box 12?" first.
7. Always show a live refund or amount-owed estimate, with the math one tap away.
8. Eligibility check as 4 or 5 plain questions on separate screens, not a wall of checkboxes. When we cannot help, say so kindly and early, and give a next step.
9. Print step: numbered instructions (1. Print. 2. Sign. 3. Put in an envelope. 4. Stamp and mail to this address), the address on screen, and a tip to send by tracked mail.
10. Same copy rules on every screen. Reading level target: 6th grade or lower. Test copy with a readability checker.
11. Phone first: check every screen at 360 px wide.
12. Trust: say who we are, that we do not sell data, show the price once ($8), no upsells.

## What our current wizard does against these rules (gaps)

- W-2 step: shows nine box fields at once with names like "Box 3 Social security wages", a Box 12 code list (D, E, F, G, AA, BB...), box 13 switches and box 14b codes on one form. Too much for this audience. Needs a one-box-per-question flow, or upload-first with confirm.
- Multiple W-2s: supported by the data model and API, but the only prompt is an "Add a W-2" button. Needs the "another W-2?" question.
- Fit check: a long list of checkboxes with long sentences and jargon (digital asset, Marketplace, Form 1095-A). Needs short yes/no screens.
- Extras and Income steps: tax terms (capital loss carryover, estimated payments). Hide them behind "Did you have any other income?" with plain examples.
- No progress count shown beyond step names, no live refund estimate.

## Done on 2026-11-05

- W-2 step rebuilt as a guided flow (`w2.step.ts`, `w2-flow.ts`): one question per screen (employer, box 1, box 2, boxes 3-6, "anything in 7, 8, 10, 12, 13?", check). Box 12/13 only when the filer says something is there. A small picture of a W-2 (`w2-diagram.component.ts`) shows where to look and sits under the input. A simple W-2 is 6 questions; joint returns add "whose W-2".
- After each W-2 the filer sees the list of jobs and a big "Did you have another W-2 in 2025?" with Yes/No buttons. Change and Remove are on each job.
- Return shell: "You'll get back about $X" / "You'll owe about $X" bar, "Step X of 11" with a progress bar, step pills moved under "All steps".
- Print step: "How to mail it" as a plain numbered list (tracked mail, keep a copy).
- Home page cut to a headline, one button, three steps and a short "Is this for me?".
- Checked in headless Chromium at 360 px against a stub API: two W-2s added, list and estimate update, no console errors. The real API was not used.

## Also done on 2026-11-05 (second pass)

- Fit check: eight yes/no questions, one per screen (`fit-questions.ts`); a Yes the wizard cannot file stops early with a kind message and free options.
- Household: short screens (married? you, anything that fits you, support anyone? who, two more questions). The reusable field templates must stay inside the `<form>` or Angular cannot find the form group.
- After the last W-2: "Is there anything else to add?" No skips the other-income, savings and credit steps.
- Independent check of the 2025 figures: see `docs/verification-2025.md`.

## Next steps (not done yet)

1. Rewrite the income, savings, credits, HSA and extras screens in the same one-question style and plain words.
2. Make the print step shorter (address, SSNs and bank details on separate screens).
3. Sign in by emailed link with no password (needs a mail provider; the API only has `LoggingAccountMailer`).
4. Phone photo of the W-2 (needs OCR and a plan for deleting the photo).
5. Spanish.
6. Sign-here arrows on the printed PDF.
7. Run the copy through a readability check and test with real users.
8. Add a Playwright test for the W-2 flow (the stub script used on 2026-11-05 was not saved in the repo).

## Sources

- IRS Direct File design guidelines, content style guide and foundational research (public repository mirrors).
- New America, tax filing solutions for low-income families.
- Live landing pages: FreeTaxUSA, Cash App Taxes, TurboTax, H&R Block (seen 2026-11-05).

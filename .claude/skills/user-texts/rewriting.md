# Rewriting existing texts: what changes with them

Read `SKILL.md` first: it says how to rewrite. This file lists what else in the repository depends on a text, and
the checks to run. The commands run from the repository's root.

## Size of a change

- Rewrite one area per commit: one page of `docs/user-guide/`, the README, or the texts of one screen.
- A rewrite changes wording only. A wrong fact found on the way is fixed in a commit of its own, so that a reviewer
  of the rewrite can trust that the meaning is the same.

## The translations

- The rules of the skill are about English. A rewrite that keeps the meaning leaves the Spanish and Russian texts
  correct, so they do not have to change in the same commit.
- When the English text changes what it says (a new text, a fact fixed), change `Strings.es.resx`,
  `Strings.ru.resx`, `docs/user-guide/es/`, `docs/user-guide/ru/`, `README.es.md` and `README.ru.md` in the same
  commit (`agents/conventions/localization.md`).
- Keep exactly the same placeholders (`{0}`, `{1}`) and plural forms (`one|other`). `TranslationCompletenessTests`
  checks them.

## A page of `docs/user-guide/` or the README

- **Headings stay as they are** unless a heading itself is unclear. The README links to its own headings
  (`#how-it-works`, `#security`). When a heading must change, change every link to it, in the three languages.
- Links, images, the names of buttons and pages in bold, paths and code stay exactly as they are.
- Lines stay within 120 characters, like the rest of the page (table rows may be longer).
- Use the same words as the screen: the guide is read next to the app.

## Texts of the app and the service (`src/*/Resources/*Strings.resx`)

- The key stays: only the `<value>` changes. Keys are names in code, not wording.
- **Find where the text is used** before you reword it (`grep -rn "<Key>" src`), so that you know what the
  placeholders hold and where the text is shown: a description under a control, a snackbar, a notification, an
  error that the service sends back to the app, or a line of the Dashboard.
- **Tests compare some texts.** Search the old wording in `tests/` (for example
  `grep -rn "looked up as" tests`) and update what you find in the same commit.
- Run the tests and the smoke test, which renders every page and wizard step in the three languages and fails on
  binding errors and exceptions:

  ```powershell
  dotnet test --solution Otools.Net.StartAsAdmin.slnx
  ./build/smoke-test.ps1
  ```

- **Screenshots show texts.** Once the wording is settled, regenerate the README pictures of the screens whose
  texts changed with `./agents/tools/screenshots.ps1` (it needs an interactive desktop).
- **The guide quotes texts.** Search the old wording in `docs/user-guide/` and the READMEs too: the troubleshooting
  page quotes errors.

## Measuring

```sh
node agents/tools/texts/find-hard-sentences.mjs docs/user-guide/03-managed-tasks.md   # one file, each sentence listed
node agents/tools/texts/find-hard-sentences.mjs                                       # every file, counts only
```

The count of an area should fall after a rewrite. A count of zero is not the goal: some listed sentences are fine,
and some hard sentences are not listed.

## Optional: a reader who has not seen the text

Only when the owner asks for it. Give a new agent only the rewritten text and one line describing the reader. Ask
it to say in its own words what each paragraph tells the reader to do or to expect, and to list the sentences that
it had to read twice. Compare its answers with what the text means.

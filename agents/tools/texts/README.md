# Texts: finding sentences that may be hard to read

File: `find-hard-sentences.mjs`. The rules it serves: the `user-texts` skill (`.claude/skills/user-texts/`) and
`agents/conventions/localization.md`. Ported from the same tool of SimpleFileExplorer on 2026-12-01.

It reads the English user texts: `README.md`, the pages of `docs/user-guide/` (not `es/` and `ru/`) and the neutral
resource files (`src/App/Resources/Strings.resx`, `src/Core/Resources/CoreStrings.resx`,
`src/Infrastructure/Resources/InfrastructureStrings.resx`). It cuts them into sentences and lists those that show a
mechanical sign of the habits that the skill describes. It writes nothing. Node.js 22+ and its own packages,
installed once (`node_modules/` is git-ignored):

```sh
npm install --prefix agents/tools/texts
```

```sh
# every file: the count per file, the highest first, and the count per sign
node agents/tools/texts/find-hard-sentences.mjs

# one or more files: each listed sentence with its line, its signs and its length, then the counts
node agents/tools/texts/find-hard-sentences.mjs docs/user-guide/07-troubleshooting.md

# every file with its sentences (long); --words changes the length limit (30 words by default)
node agents/tools/texts/find-hard-sentences.mjs --list --words 25
```

| Sign | Listed when |
|---|---|
| `long` | The sentence has more words than the limit |
| `chain` | It has two or more colons or semicolons |
| `aside` | Brackets hold three words or more and three words or more follow them in the sentence |
| `no-verb` | A paragraph's sentence of four words or more ends with a full stop and has no verb |
| `that?` | A noun is directly followed by the subject and verb of another clause ("the account your tools run as") |

- **It points at candidates only.** A listed sentence may be fine, and a hard sentence may not be listed (a pronoun
  far from its noun, an unusual word, a subject that changes). Whether a sentence reads naturally is judged by
  reading it. A count of zero is not a goal.
- `no-verb` and `that?` use the word classes that the `compromise` package guesses. It takes some verbs for nouns
  ("From now on, open StartAsAdmin…" is listed as `no-verb`) and some clauses for missing "that", so expect wrong
  listings. Paths such as `.\Admin` are cut into sentences at the dot.
- Code spans count as the one word "code": keys and commands are not prose. Code blocks and headings are left out.
  Table cells are read, without the `no-verb` sign (many cells are phrases on purpose). The README's HTML (pictures,
  captions) is not read.
- In the `.resx` files, the line is the line of the `<value>` element; placeholders count as the word "value", and a
  plural text (`one|other`) is read in its last form. Labels and buttons are in the files too: only texts that end
  with a full stop can be listed as `no-verb`.
- Sentences are cut by `parse-english`, Markdown is read by `remark-parse` with `remark-gfm` (tables).
- First run on 2026-12-01: 68 of 897 sentences listed. After the rewrite of the same day: 33 of 967, most of them
  short asides at the end of a sentence or wrong listings.

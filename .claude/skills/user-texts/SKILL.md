---
name: user-texts
description: Write and rewrite the texts that StartAsAdmin's users read, so that they sound like a person explaining the app and are understood on the first reading. Use before writing or editing any such text - a page of docs/user-guide/, the README, a label, a description, a dialog, a snackbar, a notification, an error or a refusal of the service, a wizard step - and when asked to make existing texts easier to read, more natural or more human.
---

# Texts that users read

StartAsAdmin's user texts have tended to be correct but hard to read. They were written in a compressed style: words
that grammar allows to drop were dropped, several ideas shared one sentence, and the subject changed part-way
through. This skill describes the language to write instead, the habits to look for, and how to rewrite an existing
text without changing what it says.

It covers the manner of writing. Where texts live, the three languages, key names, placeholders and plurals are in
`agents/conventions/localization.md`. Read that note too; both apply. Every rule here is about the English text:
the Spanish and Russian texts are translations of it (see [rewriting.md](rewriting.md)).

## The reader

Write for a person who uses Windows with a standard account and a separate Admin account, and who wants their
hardware monitor or fan tool to start without a password prompt.

- English is often not their first language. They know everyday English and read it carefully, word by word. A
  sentence that leaves a word out, or that depends on an idiom, costs them a second reading.
- They read one text at a time, at the moment they need it: one description under a wizard step, one error in the
  Dashboard, one paragraph of the guide found from the troubleshooting page. They have not read the rest, and they
  do not know how the service works inside.
- The texts are translated. A translator sees each text alone, and translation tools need complete sentences to find
  what each word belongs to.

The one test for every sentence: **could you say it aloud to this person, sitting next to them at the screen, and
would they understand it the first time?** Nobody says "Passwords are readable by SYSTEM only." to a person. They say
"Only SYSTEM can read the passwords."

## Why the texts come out compressed

Knowing the causes helps you notice the habit in your own draft.

- You know the feature, so a shortened sentence feels complete to you. The reader does not have what you know.
- The agent notes in `agents/` are terse on purpose (one fact per bullet). That style is right for those notes and
  wrong for users. Do not carry it over, and do not copy a sentence from a note into a user text.
- A description under a control has little room, especially in Russian (about 30 % longer). The answer to the room
  is never to drop words: keep one complete sentence on screen and move the rest to the user guide.

## The habits to look for

Each habit below is a sign that a sentence may be hard, not a ban. A sentence that shows one of them and still
passes the test above can stay. The examples come from StartAsAdmin's texts. They show the habits; they are not
patterns to copy, and the right rewrite always depends on what the text says. More pairs, by kind of text, are in
[examples.md](examples.md).

### Dropped words

**Keep "that", "which" and "who".** When they are dropped, the reader meets two nouns in a row and must work out
where the second clause starts.

- Before: A **managed task** is a program StartAsAdmin starts for you at logon.
- After: A **managed task** is a program that StartAsAdmin starts for you at logon.

**Give every sentence a subject and a verb.** A description without a verb leaves the reader to guess what is being
said about the thing.

- Before: Accounts whose password the service has stored.
- After: This section lists the accounts whose passwords the service has stored.

**Write the whole clause.** Clauses shortened to "-ing" and "-ed" forms, or to a few words in brackets, read like
notes.

- Before: The password of your Admin account (asked once, while setting up)
- After: The password of your Admin account. StartAsAdmin asks for it once, during setup.

**Name the thing that a number or a value is.** "0 starts it right after logon" makes the reader guess what 0 is.

- Before: 0 starts it right after logon.
- After: A delay of 0 starts the program right after logon.

### Too much in one sentence

**One idea per sentence.** A sentence over about 25 words, or one with two colons, or with a semicolon, usually holds
several ideas. Give each idea its own sentence. Use at most one colon in a sentence, and prefer a full stop to a
semicolon.

- Before: StartAsAdmin asks Windows to verify it; a typo is reported right away.
- After: StartAsAdmin asks Windows to verify the password, so you find out about a typo right away.

**Keep asides out of the middle.** A path, an example or an exception placed in brackets or between dashes between
the subject and its verb breaks the sentence. Finish the sentence, then give the aside a sentence of its own.

- Before: Unless you set them yourself (developers sometimes do, for profiling tools), remove them …
- After: Developers sometimes set these variables for profiling tools. If you did not set them yourself, remove
  them …

**Say the condition first, then what happens.** Start with "If" or "When". Say the rule before its exception.

- Before: Removing an account makes tasks that use it fail until the account is added again.
- After: If you remove an account, the tasks that use it fail until you add the account again.

### Who does what

**Choose one subject and keep it.** The best subject is the reader ("you") when the reader acts, and StartAsAdmin,
the service or Windows when the app acts. A sentence in which a thing "is done" hides who does it, and in this app
it matters whether the app, the service (SYSTEM) or Windows does it.

- Before: StartAsAdmin is copied to `C:\Program Files\Otools.net\StartAsAdmin` and the service starts.
- After: StartAsAdmin copies itself to `C:\Program Files\Otools.net\StartAsAdmin` and starts the service.

**Make every pronoun easy to resolve.** "It", "its", "one", "them", "those" and "they" must point at one noun, and
that noun must be close by. A description, an error or a notification is read alone, so its first sentence must
name the thing. When a pronoun could point at two nouns, repeat the noun. Repeating a noun is not bad style here.

- Before: Enter your **Admin account** and its password. Windows checks it before it is stored.
- After: Enter your **Admin account** and its password. Windows checks the password before StartAsAdmin stores it.

**Put steps in the order in which the reader does them**, one action per clause, each with its verb (type, click,
tick, choose, open).

### Words

**Use the words that a person would say.** Replace a phrase that is unusual, literary or an idiom with the everyday
one: "swap" → "replace", "preceded" → "came before", "e.g." → "for example", "prompting programs" → "programs that
ask for the password". Keep the names on screen exactly as they are (**Restart as administrator**, **Managed
tasks**, *Task Scheduler*), and use the same word for the same thing everywhere: the "setup wizard", not also the
"first-run wizard".

**Unpack stacked possessives and stacked nouns** when there are two or more in a row ("the task wizard's Review
step", "the Admin account's password"): use "of" or a "that" clause.

### Tables and lists

A table cell or a list item is read like any other text. Write it as a sentence or a clear phrase with its verb.
Introduce a list with a complete sentence, and make each item a sentence of its own rather than a part of one long
sentence joined by semicolons.

- Before: | **Help** | This guide. |
- After: | **Help** | Shows this guide. |

## What not to do

- **Do not chop the text into very short sentences.** A row of four-word sentences is as tiring as one long
  sentence. When two ideas depend on each other, join them with "so", "because", "but" or "when".
- **Do not add anything.** No new facts, no reassurance, no "please", "simply", "just" or "easily", no introduction
  before the point. A rewrite says what the text said, in more words where the words were missing.
- **Do not make buttons, menu items, titles, column headings, check box labels and tooltips into sentences.** They
  stay short phrases ("Restart as administrator", "Run elevated (as administrator) — without a UAC prompt"). This
  skill is about the texts that explain.
- **Do not formalise.** Contractions stay ("can't", "don't").
- **Do not change the security meaning.** Who may do what (an elevated administrator, a standard user, SYSTEM), and
  what is blocked, refused or only warned about, must read exactly as strong as before.

## Writing a new text

1. Decide what the reader needs to know at this place, and in what order. Write that, not everything you know.
2. Write it the way you would say it to the reader. Then check the draft against the habits above.
3. For a description under a control, keep one complete sentence that says what the control does. Put the reasons,
   the examples and the exceptions in the user guide.
4. Read every sentence alone, apart from its neighbours, and apply the test.
5. Write the Spanish and Russian texts from the finished English one (`localization.md`).

## Rewriting an existing text

1. Read the whole text to learn what it says. If a sentence can be understood in two ways, find the fact in the code
   (for a text with placeholders, find where it is formatted: `grep -rn "<Key>" src`) or in `agents/`. If you still
   can't tell, ask. Never choose a meaning by guessing.
2. Mark the sentences that you had to read twice, and those that show a habit.
3. Rewrite each one with the smallest change that passes the test: first add the missing words, then split the
   sentence, and reorder it only when those two are not enough. Meaning drifts most when a sentence is restructured.
4. Compare the new text with the old one, sentence by sentence. These must be unchanged: every fact and number, every
   condition, the scope ("all", "some", "only", "every"), the strength ("must", "can", "may", "never"), each name of
   a button, page, setting or account, each placeholder, and what each pronoun pointed at.
5. Leave alone the sentences that already read well. A rewrite is not a reason to reword everything.
6. Follow [rewriting.md](rewriting.md) for what else changes with a text: the translations, tests that compare
   texts, headings that links point to, screenshots.

`node agents/tools/texts/find-hard-sentences.mjs` lists the sentences that show a mechanical sign of the habits and
counts them per file (`agents/tools/texts/README.md`). Use it to choose where to start and to see what is left. It
can't tell whether a sentence reads naturally: that judgement is yours.

## Where these rules come from

They are the common rules of the published guides on writing English for readers of other languages and for
translation: tekom's *English for Non-Native Writers*, the edX guide to global English, GitHub Docs' "Writing content
to be translated" and ASD-STE100 Simplified Technical English. One of their rules is not followed here: they avoid
contractions, and StartAsAdmin keeps them.

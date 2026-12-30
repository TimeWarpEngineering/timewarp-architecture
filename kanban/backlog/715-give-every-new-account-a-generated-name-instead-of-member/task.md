# Give every new account a generated name instead of Member

## Description

Every account starts with the display name "Member", so the admin list is a
column of identical names. When a customer asks for help, neither side can say
which account it is without reading out an id.

Give each account a readable name made from its principal id, in the way the
avatar already is. It holds no personal data, the customer can read it to us,
and they can change it in their profile whenever they like.

Steven, 2026-12-28: "I think we should generate a member name … so that
everything doesn't say member."

## Propagation

required

## What exists today (master, 2026-12-28)

- `ProfilePreferenceDefaults.DisplayName` is the constant "Member". The first
  `GetProfile` creates the profile with it.
- The avatar comes from the principal id
  (`MultiavatarGenerator.Generate(principalId)` in `get-profile-handler-application.cs`).
  Nothing in the TimeWarp repos makes a name from an id.
- An account whose profile was never opened has no profile row, and the admin
  list shows "—" for it.
- An account created with Microsoft 365 stores the person's name on
  `Principal.DisplayName`, but its profile still starts as "Member".
- Merging two accounts decides whether a name was chosen by comparing it with
  the text "Member" (`profile-merge-step-application.cs`).

## Decisions

- **Order of names:** the name the person chose, then the name Microsoft 365
  gave, then the generated name.
- **Same id, same name**, every time and on every machine, like the avatar.
- **Shape:** two plain words and a short number, for example "Amber Falcon
  4821". Easy to say on the phone and to spell. The number makes two equal names
  unlikely, not impossible, so the id stays the only real key.
- **No personal data,** and the id cannot be worked out from the name.
- **It is an ordinary display name** once given: editable, with the same length
  limit. Clearing it in the profile brings the generated one back.

## Requirements

- An administrator can search and sort by the generated name. That is the point
  of it, so it must work for the stored data and not only on screen.
- Accounts that already exist and still say "Member", and accounts with no
  profile yet, get their generated name too. A name someone chose is never
  changed, not even if they chose "Member". If the stored data cannot tell
  those apart, treat "Member" as not chosen and say so in the results.
- Account merge keeps a chosen name over a generated one, without comparing with
  a fixed text.
- The word lists are short, neutral and reviewed: no words that are rude, or
  become rude in a pair, and none about people, religion, nationality or
  politics. Words that are hard to tell apart when spoken are left out.
- The person sees the name in their profile, with a line that says they can
  change it and can give it to support.
- Agent accounts: check what they show today, and keep the name they registered
  with if they have one.

## Open question

Where the generator lives: in this repo, or beside the avatar generator in
timewarp-multiavatar so that other apps can use it. Default if nobody decides:
here, in the profile feature, with no new package.

## Checklist

- [ ] Generator with fixed examples in the tests, so that a change of the word lists is noticed
- [ ] New accounts get the right name for passkey and Microsoft 365
- [ ] Existing "Member" accounts and accounts with no profile
- [ ] Admin list and account page show, search and sort by it
- [ ] Merge no longer compares with "Member"
- [ ] Profile page text
- [ ] Documentation that names the "Member" default

## Session

Created: 7ef948fc-fb79-4fad-a956-513f8ad91c1d (2026-12-28), from CodeAlta session 01a2a7af-473b-7716-8c09-1d6a65247058

## Resume note

2026-12-30

```text
Launch note, 2026-12-30. Steven asked for this now, so it is no longer backlog work.

- The open question is settled by its default: the generator lives in this repository, in the profile feature, with no new package.
- An account that was merged into another one stays in the admin list as a record, often with no profile, and shows "—" today. It gets its generated name in the list too, beside "Merged into …". Merging never copies a generated name over the name of the account that stays.
- Merged since the card was written: 674 (several Microsoft 365 accounts for one person), 719 (Directory sync as an app page), 720 (card rule for page sections, in the `tw-blazor` skill), 721 (organization labels). Directory sync also shows and creates people: a person it creates has the name from Microsoft 365, not a generated one.
- An app built from this template takes this change right after it merges, with accounts that already exist. Existing accounts must get their names without a manual step.
- Evidence: a `covers` clause may name only UI files this task changed. One other name voids it.
```

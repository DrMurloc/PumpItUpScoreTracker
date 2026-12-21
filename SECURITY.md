# Security

**Found a problem?** Report it privately: Security, Advisories, *Report a vulnerability* on this repository. Never open a
public issue or pull request for it. You'll get an answer, and it's fixed before anything is made public.

## Remembered PIUGAME passwords

PIU Scores can remember your piugame.com login on one device, so an import is one tap.

- **Your password is never saved in the database or written to a log,** not even encrypted.
- **Unlocking it takes three things kept in three places:** the locked copy in your browser, a key in the database, and a
  master key that never leaves Azure Key Vault. Any two are useless without the third.
- **Each import uses it once,** swaps it for a short-lived piugame session, and drops it.
- **Forget everywhere** makes the copy on every device useless. The site can do the same for everyone at once if something
  goes wrong.

**What this doesn't cover.** The sign-in runs on the site's server, so the site could read your password at the moment you
import, the same as when you type it. So could someone who controls both that server and the key vault, or the page in
your browser. Use a password for piugame that you use nowhere else.

In the code, this is held by `CredentialHygieneTests` and the specs IMPORT-014, IMPORT-015, IMPORT-017 and QUICKREC-014.

# Contributing

Thank you for helping. English and German are both fine. *Deutsch ist genauso willkommen.*

**Bugs.** Open an issue and say what you did, what you expected and what happened instead. The version number is in the program under “For grown-ups”. Please leave out names, email addresses and screenshots with personal details, because issues are public.

**Code.** Discuss larger changes in an issue before you start. The source must compile with the C# 5 compiler that ships with Windows, and also with .NET 10 for the web, so please avoid newer language features. Before you open a pull request:

```
bash werkzeug/buehne.sh .                       # Windows test version
bash werkzeug/pruefe.sh . test <group>          # self-tests that cover your change
dotnet build netz/probe                         # web version compiles
python werkzeug/worte.py .                      # every German text has an English one
```

**Texts.** German is the original. English lives in `inhalt/daten/en`. Onno never advertises, and there are no emojis in the program.

**Songs, sounds and pictures.** Only send what you made yourself or what is clearly free: public domain, CC0 or CC BY. Name the source and the licence, and add a line to the matching list in `inhalt/lizenzen`. No CC BY-SA, NC or ND material, no copies of current editions, no lyrics that are still protected.

**AI.** You may use it, much of this project was made that way. Check the result yourself and say so in the pull request.

**Licence.** By contributing you agree that your work is published under the licence of this project (see `LICENSE`), and you confirm that you have the right to do so. You also allow the maintainer to publish it as part of the official apps in the App Store, Google Play and the Microsoft Store, because the terms of those stores do not go well with the licence otherwise.

-- Wahlweise, nur wenn jemand die Links aus „Song teilen“ mit Müll füllt (im Studio steht dann tagelang „Gerade sind sehr viele Links unterwegs“). Braucht 0008.
-- Zuerst nachsehen: wie viel an welchem Tag kam und wie viel davon nie jemand geöffnet hat. Ein echter Link wird fast immer geöffnet, denn dafür ist er da
select wann::date tag, konto is not null mit_konto, count(*) links, count(*) filter (where not geholt) nie_geoeffnet, round(sum(groesse) / 1e6, 1) mb from klavier.verschickt group by 1, 2 order by 1 desc, 2 limit 60;

-- Dann den Müll löschen: den Tag einsetzen, die beiden Striche davor wegnehmen und nur diese Zeile ausführen. Rührt nichts an, was schon einmal geöffnet wurde oder zu einem Konto gehört
-- delete from klavier.verschickt where konto is null and not geholt and wann::date = date '2026-01-31';

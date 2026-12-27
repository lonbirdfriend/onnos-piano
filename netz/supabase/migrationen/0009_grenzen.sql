-- Damit ein einzelner Mensch die Datenbank nicht füllen kann, und damit jede Nacht wirklich aufgeräumt wird, auch wenn niemand vorbeikommt.
-- Die Webseite und das Programm laufen mit und ohne diese Datei. Voraussetzung: pg_cron. Ist es nicht zu haben, sagt die Ausgabe das, alles andere gilt trotzdem
begin; -- alles oder nichts
do $$ begin
  if to_regclass('klavier.verschickt') is null then raise exception 'Erst 0008_song_link ausführen, dann diese Datei. Nichts geändert'; end if;
  if to_regprocedure('klavier.nachts()') is not null then raise exception '0009 ist hier schon gelaufen. Nichts geändert'; end if;
end $$;

-- ---------- Frühere Fassungen: je Konto höchstens 20 und höchstens 8 MB, die neuesten bleiben ----------
-- Die jüngste von jedem Spielstand bleibt länger liegen (bis 40 und 14 MB): Ist er gelöscht, ist sie die einzige Kopie.
-- Zusammen mit den sechs Spielständen zu je 1 MB kommt ein Konto damit nie über 20 MB. Gewöhnlich sind es ein paar hundert KB
create function klavier.stand_begrenzen() returns trigger language plpgsql security definer set search_path = '' as $$
begin
  delete from klavier.spielstand_alt a using (select b.ctid id, row_number() over (order by b.abgelegt desc, b.fassung desc) nr, row_number() over (partition by b.fach order by b.abgelegt desc, b.fassung desc) je, sum(octet_length(b.inhalt)) over (order by b.abgelegt desc, b.fassung desc rows unbounded preceding) menge from klavier.spielstand_alt b where b.konto = new.konto) x
    where a.konto = new.konto and a.ctid = x.id and (x.nr > case when x.je = 1 then 40 else 20 end or x.menge > case when x.je = 1 then 14000000 else 8000000 end);
  return null;
end $$;
create trigger begrenzen after insert on klavier.spielstand_alt for each row execute function klavier.stand_begrenzen();

-- ---------- „Problem melden“: Bei IPv6 zählt auch der größere Block (/48), denn ein Anschluss hat oft viele /64 ----------
alter table klavier.problem add column netz_block bytea;
create function klavier.netz_block(a text) returns bytea language plpgsql security definer set search_path = '' as $$
begin
  begin if family(a::inet) <> 6 then return null; end if; a := network(set_masklen(a::inet, 48))::text; exception when others then return null; end;
  return sha256(klavier.netz_aus(a) || '\x48'::bytea);
end $$;
create or replace function public.problem_annehmen(p_schluessel text, p_kennung text, p_worte text[], p_seite text, p_titel text, p_netz text, p_bild text default null) returns jsonb language plpgsql security definer set search_path = '' as $$
declare p klavier.problem; w integer[]; n bytea; g bytea; b bytea; a integer; da boolean;
begin
  perform klavier.melde_pruefe(p_schluessel); perform klavier.probleme_raeumen();
  if p_kennung !~ '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' or length(p_seite) > 40 or coalesce(cardinality(p_worte), 0) > 400 or length(p_bild) > 1000100 then raise exception 'unlesbar'; end if;
  perform pg_advisory_xact_lock(715001); -- einer nach dem anderen, sonst rutschen gleichzeitige unter den Grenzen durch
  select array_agg(distinct hashtext(x) order by hashtext(x)) into w from unnest(p_worte) x; w := coalesce(w, '{}');
  select * into p from klavier.problem where kennung = p_kennung::uuid; da := found;
  if da and p.nr is not null then return jsonb_build_object('id', p.id, 'nr', p.nr); end if;
  if not da then
    n := klavier.netz_aus(btrim(split_part(coalesce(p_netz, ''), ',', 1)));
    g := klavier.netz_block(btrim(split_part(coalesce(p_netz, ''), ',', 1)));
    if (select count(*) from klavier.problem where tag = current_date and netz = n) >= 8 or g is not null and (select count(*) from klavier.problem where tag = current_date and netz_block = g) >= 16 or (select count(*) from klavier.problem where tag = current_date) >= 60 then raise exception 'zu_viele'; end if;
    if p_bild is not null then begin b := decode(p_bild, 'base64'); exception when others then raise exception 'unlesbar'; end; if octet_length(b) > 750000 then raise exception 'zu_gross'; end if; if substr(b, 1, 3) <> '\xffd8ff'::bytea then raise exception 'unlesbar'; end if; end if;
    -- Alle Bilder zusammen höchstens 60 MB. Ist das voll, kommt die Meldung trotzdem an, nur ohne Bild
    if b is not null and (select coalesce(sum(octet_length(bild)), 0) from klavier.problem where bild is not null) + octet_length(b) > 60000000 then b := null; end if;
    insert into klavier.problem (kennung, netz, netz_block, worte, seite, bild) values (p_kennung::uuid, n, g, w, p_seite, b) returning * into p;
  end if;
  -- Fast dieselben Worte: gleiche geteilt durch alle zusammen, ab drei Vierteln. Ganz kurze Texte nur, wenn sie genau gleich sind und von derselben Seite kommen
  select o.nr into a from klavier.problem o cross join lateral (select count(*) g from (select unnest(o.worte) intersect select unnest(p.worte)) i) x
    where o.nr is not null and o.id <> p.id and o.wann > now() - interval '90 days' and cardinality(p.worte) > 0
      and (o.worte = p.worte and o.seite = p.seite or least(cardinality(o.worte), cardinality(p.worte)) >= 4 and x.g >= .75 * (cardinality(o.worte) + cardinality(p.worte) - x.g))
    order by x.g desc, o.wann desc limit 1;
  return jsonb_build_object('id', p.id, 'nr', null, 'aehnlich', a, 'titel', klavier.sauber(coalesce(p_titel, '')), 'nochmal', da);
end $$;
create or replace function klavier.probleme_raeumen() returns void language sql security definer set search_path = '' as $$
  update klavier.problem set bild = null where bild is not null and wann < now() - interval '30 days';
  update klavier.problem set netz = null, netz_block = null where (netz is not null or netz_block is not null) and tag < current_date;
  delete from klavier.problem where wann < now() - interval '180 days' or nr is null and wann < now() - interval '2 days';
  select klavier.versand_raeumen();
$$;

-- ---------- Jede Nacht ----------
-- Alle Abdrücke von Netzadressen vom Vortag, alte Bilder und Meldungen, nie geöffnete Links nach einem Jahr, frühere Spielstände nach 90 Tagen. Vorher geschah das nur, wenn jemand die passende Funktion aufrief
create function klavier.nachts() returns void language sql security definer set search_path = '' as $$
  select klavier.probleme_raeumen();
  delete from klavier.salz where tag < current_date; delete from klavier.hoerer where tag < current_date; update klavier.meldung set netz = null where netz is not null and tag < current_date;
  delete from klavier.spielstand_alt where abgelegt < now() - interval '90 days';
$$;
revoke all on function klavier.stand_begrenzen(), klavier.netz_block(text), klavier.nachts(), klavier.probleme_raeumen() from public, anon, authenticated;
do $$ begin
  if exists (select 1 from pg_available_extensions where name = 'pg_cron') then
    begin create extension if not exists pg_cron; perform cron.schedule('klavier-nachts', '7 0 * * *', 'select klavier.nachts()');
    exception when others then raise notice 'pg_cron ließ sich nicht einschalten (%): klavier.nachts() muss jemand anderes täglich aufrufen', sqlerrm; end;
  else raise notice 'pg_cron gibt es hier nicht: klavier.nachts() muss jemand anderes täglich aufrufen'; end if;
end $$;
commit;

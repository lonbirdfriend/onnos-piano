-- Songs verschicken: ein Link /song/<id> für genau die Leute, die ihn bekommen. Steht nie auf dem Board, geht auch ohne Konto.
-- Eigene Tabelle statt einer Spalte in klavier.song: So können Liste, Suche, Sterne und Rangfolge sie gar nicht erst finden. Ohne diese Datei läuft alles andere weiter, nur Links gibt es dann keine
begin; -- alles oder nichts
do $$ begin
  if to_regclass('klavier.ausgeblendet') is null then raise exception 'Erst 0007_ausblenden ausführen, dann diese Datei. Nichts geändert'; end if;
  if to_regclass('klavier.verschickt') is not null then raise exception '0008 ist hier schon gelaufen. Nichts geändert'; end if;
end $$;
create table klavier.verschickt (
  id        text primary key,
  konto     uuid references klavier.konto (id) on delete cascade, -- leer: ohne Anmeldung verschickt
  marke     bytea unique, -- nur ohne Konto. Abdruck aus einem Schlüssel, den allein das Gerät kennt, und dem Song: Damit lässt sich der Link abschalten, und zwei Songs desselben Geräts sind hier nicht als solche zu erkennen
  titel     text not null check (char_length(titel) between 2 and 40),
  datei     text not null check (octet_length(datei) <= 262144),
  abdruck   bytea not null, sekunden integer not null, bpm integer not null, spuren smallint not null, bild jsonb not null,
  von       text, -- Kennung des Vorbilds, vom Board oder selbst verschickt. Kein Verweis: Ist es weg, zeigt sich einfach nichts mehr
  groesse   integer not null,
  wann      timestamptz not null default now(),
  geoeffnet date not null default current_date, -- auf eine Woche genau, nur zum Aufräumen
  geholt    boolean not null default false, -- hat ihn überhaupt schon jemand geöffnet? Daran erkennt man Müll, siehe wahlweise/links_aufraeumen.sql
  status    smallint not null default 0 check (status in (0, 1, 2)), geprueft timestamptz, -- wie in klavier.song
  check ((konto is null) = (marke is not null))
);
create unique index verschickt_konto on klavier.verschickt (konto, abdruck, titel) where konto is not null;
create index verschickt_geoeffnet on klavier.verschickt (geoeffnet); create index verschickt_abdruck on klavier.verschickt (abdruck);
create table klavier.versand_meldung (
  id     bigint generated always as identity primary key,
  song   text not null references klavier.verschickt (id) on delete cascade, konto uuid references klavier.konto (id) on delete cascade,
  netz   bytea, tag date not null default current_date, grund smallint not null check (grund between 1 and 6),
  zaehlt boolean not null, offen boolean not null default true, wann timestamptz not null default now(), unique (song, konto)
);
-- Was heute verschickt wurde, je Netz (täglich gesalzener Abdruck wie in 0003). Dazu zwei Töpfe für alle zusammen: leerer Abdruck = ohne Konto, eine 1 = mit Konto. Läuft der eine voll, geht der andere weiter
create table klavier.versand (tag date not null default current_date, netz bytea not null, anzahl integer not null default 0, menge bigint not null default 0, versuche integer not null default 0, primary key (tag, netz));
alter table klavier.verschickt enable row level security; alter table klavier.versand_meldung enable row level security; alter table klavier.versand enable row level security;

-- ---------- Helfer ----------
-- Zwölf Monate nicht geöffnet: weg. Die Woche dazu, weil „geoeffnet“ bis zu einer Woche hinterherhinkt
create function klavier.versand_raeumen() returns void language sql security definer set search_path = '' as $$
  delete from klavier.verschickt where geoeffnet < (current_date - interval '12 months 8 days')::date;
  delete from klavier.versand where tag < current_date;
  update klavier.versand_meldung set netz = null where netz is not null and tag < current_date;
$$;
create function klavier.marke(schluessel text, abdruck bytea, titel text) returns bytea language sql immutable set search_path = '' as
$$ select sha256(convert_to(schluessel, 'UTF8') || abdruck || convert_to(titel, 'UTF8')) $$;

-- Dieselbe Form wie klavier.zeige, damit jeder alte Aufrufer damit zurechtkommt. Nie dabei: ein Name. „nach“: Titel eines Vorbilds, das selbst nur verschickt wurde, ohne dessen Link zu verraten
create function klavier.zeige_versand(s klavier.verschickt) returns jsonb language sql stable security definer set search_path = '' as $$
  select jsonb_build_object('id', s.id, 'titel', s.titel, 'name', null, 'sekunden', s.sekunden, 'bpm', s.bpm, 'spuren', s.spuren, 'bild', s.bild, 'wann', s.wann, 'sterne', 0, 'gehoert', 0, 'gesternt', false, 'verschickt', true,
    'meiner', s.konto is not distinct from auth.uid() and auth.uid() is not null,
    'von', (select jsonb_build_object('id', o.id, 'titel', o.titel, 'name', jsonb_build_array(k.name_a, k.name_b, k.name_nr)) from klavier.song o join klavier.konto k on k.id = o.konto where o.id = s.von and o.status = 0 and not k.gesperrt),
    'nach', (select o.titel from klavier.verschickt o left join klavier.konto k on k.id = o.konto where o.id = s.von and o.id <> s.id and o.status = 0 and not coalesce(k.gesperrt, false)))
    || case when s.konto = auth.uid() then jsonb_build_object('status', s.status) else '{}' end $$;

-- Leer, wenn es unter der Kennung nichts Verschicktes zu sehen gibt
create function klavier.versand_sichtbar(p_id text) returns klavier.verschickt language sql stable security definer set search_path = '' as $$
  select x.* from klavier.verschickt x left join klavier.konto k on k.id = x.konto where x.id = p_id and (x.status = 0 and not coalesce(k.gesperrt, false) or x.konto = auth.uid() or klavier.ist_admin()) $$;

-- Bei IPv6 hat ein Anschluss oft viele /64 zur Hand. Darum zählt daneben der größere Block (/48) mit. Bei IPv4 leer
create function klavier.netz_grob() returns bytea language plpgsql security definer set search_path = '' as $$
declare k jsonb := coalesce(nullif(current_setting('request.headers', true), ''), '{}')::jsonb; a text;
begin
  a := btrim(coalesce(k ->> 'cf-connecting-ip', split_part(coalesce(k ->> 'x-forwarded-for', ''), ',', 1)));
  begin if family(a::inet) <> 6 then return null; end if; a := network(set_masklen(a::inet, 48))::text; exception when others then return null; end;
  return sha256(klavier.netz_aus(a) || '\x48'::bytea); -- noch einmal abgedruckt, sonst fiele er mit seinem ersten /64 zusammen
end $$;

-- ---------- Verschicken und wieder abschalten ----------
-- Dieselbe Prüfung wie beim Board, also auch keine eigenen Aufnahmen. Mitgelieferte Beispielsongs dürfen verschickt werden: Beim ersten Start liegt einer im Studio, er ist von uns, und niemand gibt ihn hier als seinen aus.
-- p_schluessel: würfelt das Gerät einmal und behält ihn. Derselbe Absender bekommt für denselben Song mit demselben Titel denselben Link. Zwei verschiedene bekommen zwei, sonst könnte der eine dem anderen den Link abschalten
-- Was am Song nicht passt, kommt als {"fehler": …} zurück statt als Ausnahme: Eine Ausnahme nähme auch das Zählen zurück, und dann dürfte man beliebig oft daneben liegen
create function public.song_verschicken(p_titel text, p_datei text, p_schluessel text default null) returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto; b klavier.songbefund; ti text; s klavier.verschickt; m bytea; nz bytea; ng bytea; topf bytea; n integer; g bigint; gr integer; w text;
begin
  if auth.uid() is not null then k := klavier.ich(); if k.gesperrt then raise exception 'gesperrt'; end if;
  elsif p_schluessel is null then raise exception 'unlesbar'; end if;
  if p_schluessel is not null and p_schluessel !~ '^[A-Za-z0-9_-]{32,64}$' then raise exception 'unlesbar'; end if;
  -- Erst zählen, dann rechnen. Die Zeile bleibt bis zum Ende gesperrt: Aus einem Netz rechnet immer nur einer
  if k.id is not null then perform klavier.zaehle('versuch', 60);
  else
    nz := klavier.netz(); ng := klavier.netz_grob();
    insert into klavier.versand as v (netz, versuche) values (nz, 1) on conflict (tag, netz) do update set versuche = v.versuche + 1 returning versuche into n; if n > 60 then raise exception 'zu_viele'; end if;
    if ng is not null then insert into klavier.versand as v (netz, versuche) values (ng, 1) on conflict (tag, netz) do update set versuche = v.versuche + 1 returning versuche into n; if n > 180 then raise exception 'zu_viele'; end if; end if;
  end if;
  begin ti := klavier.titel_pruefe(p_titel); b := klavier.song_pruefe(p_datei, ti);
  exception when raise_exception then return jsonb_build_object('fehler', sqlerrm); when others then return jsonb_build_object('fehler', 'unlesbar'); end;
  if exists (select 1 from klavier.bekannt where abdruck = b.abdruck and was = 'gesperrt') then return jsonb_build_object('fehler', 'song_gesperrt'); end if;
  perform pg_advisory_xact_lock(715002); -- einer nach dem anderen, sonst rutschen gleichzeitige unter den Grenzen durch
  perform klavier.versand_raeumen(); m := klavier.marke(p_schluessel, b.abdruck, ti);
  select * into s from klavier.verschickt where konto = k.id and abdruck = b.abdruck and titel = ti;
  if not found then
    select * into s from klavier.verschickt where marke = m;
    if found and k.id is not null then update klavier.verschickt set konto = k.id, marke = null where id = s.id returning * into s; end if; -- vorhin ohne Konto verschickt, jetzt angemeldet: gehört ab jetzt dazu
  end if;
  if s.id is not null then
    if s.status > 0 then return jsonb_build_object('fehler', 'song_gesperrt'); end if;
    update klavier.verschickt set geoeffnet = current_date where id = s.id; return klavier.zeige_versand(s) || jsonb_build_object('neu', false);
  end if;
  -- Grenzen, nur für neue. Je Netz oder Konto, am Tag für den ganzen Topf, und was insgesamt liegen darf: Die kostenlose Datenbank fasst 500 MB, und das Board braucht auch Platz
  gr := octet_length(b.datei); topf := case when k.id is null then ''::bytea else '\x01'::bytea end;
  if k.id is not null then
    select coalesce(max(anzahl) filter (where was = 'verschickt'), 0), coalesce(max(anzahl) filter (where was = 'verschickt_kb'), 0) into n, g from klavier.menge where konto = k.id and tag = current_date and was in ('verschickt', 'verschickt_kb');
    if n >= 20 or g * 1000 + gr > 1000000 then w := 'zu_viele'; end if;
    select count(*), coalesce(sum(groesse), 0) into n, g from klavier.verschickt where konto = k.id; if n >= 200 or g + gr > 10000000 then w := 'links_voll'; end if;
  else
    select anzahl, menge into n, g from klavier.versand where tag = current_date and netz = nz; if n >= 30 or g + gr > 500000 then w := 'zu_viele'; end if;
    if ng is not null then select anzahl, menge into n, g from klavier.versand where tag = current_date and netz = ng; if n >= 90 or g + gr > 1500000 then w := 'zu_viele'; end if; end if;
  end if;
  if w is null then
    select anzahl, menge into n, g from klavier.versand where tag = current_date and netz = topf; if n >= 400 or g + gr > 10000000 then w := 'voll'; end if;
    select count(*), coalesce(sum(groesse), 0) into n, g from klavier.verschickt where (konto is null) = (k.id is null); if n >= 10000 or g + gr > 100000000 then w := 'voll'; end if;
  end if;
  if w is not null then return jsonb_build_object('fehler', w); end if;
  if k.id is not null then insert into klavier.menge as x (konto, was, tag, anzahl) values (k.id, 'verschickt', current_date, 1), (k.id, 'verschickt_kb', current_date, ceil(gr / 1000.0)) on conflict (konto, was, tag) do update set anzahl = x.anzahl + excluded.anzahl; end if;
  insert into klavier.versand as v (netz, anzahl, menge) select x, 1, gr from unnest(array[topf, nz, ng]) x where x is not null on conflict (tag, netz) do update set anzahl = v.anzahl + 1, menge = v.menge + gr;
  insert into klavier.verschickt (id, konto, marke, titel, datei, abdruck, sekunden, bpm, spuren, bild, von, groesse)
    values (klavier.neue_id(), k.id, case when k.id is null then m end, ti, b.datei, b.abdruck, b.sekunden, b.bpm, b.spuren, b.bild, b.von, gr) returning * into s;
  return klavier.zeige_versand(s) || jsonb_build_object('neu', true);
end $$;

-- Löscht wirklich. Ob es die Kennung nicht gibt oder sie jemand anderem gehört, ist von außen nicht zu unterscheiden
create function public.song_abschalten(p_id text, p_schluessel text default null) returns void language plpgsql security definer set search_path = '' as $$
begin
  delete from klavier.verschickt where id = p_id and (konto = auth.uid() or marke = klavier.marke(p_schluessel, abdruck, titel));
  if not found then raise exception 'nicht_da'; end if;
end $$;

-- Die eigenen Links, für die Konto-Seite
create function public.song_verschickte() returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  return coalesce((select jsonb_agg(klavier.zeige_versand(s) order by s.wann desc) from klavier.verschickt s where s.konto = auth.uid()), '[]');
end $$;

-- ---------- Die Songdatei, wie in 0003, aber auf dem Stand vom Studio. Gilt auch fürs Board ----------
-- Neu: 192 Takte statt 64 und die Effekte je Baustein, solche Songs kamen bisher als „unlesbar“ zurück. Was für alte Songs herauskommt, bleibt gleich, auch ihr Abdruck.
-- Neu: Was das Studio nur einmal schreibt, darf auch nur einmal dastehen, und eine „fein“-Zeile hat höchstens 30 Felder. Sonst rechnet der Server an einer kleinen, böse gebauten Datei sekundenlang
create or replace function klavier.song_pruefe(p_datei text, p_titel text) returns klavier.songbefund language plpgsql stable set search_path = '' as $$
declare
  arten constant text[] := array['beat', 'bass', 'akkorde', 'melodie', 'eigen', 'klang', 'loop'];
  roh text; t text[]; n integer; raus text[] := '{}'; druck text[] := '{}'; b klavier.songbefund; i integer; d double precision; x text;
  bpm_ double precision; ende double precision := 0; harmonie boolean := false; feinda boolean := true;
  m_lang double precision[] := '{}'; m_art integer[] := '{}'; m_noten integer[] := '{}'; blocks integer := 0; noten integer := 0; ereignisse double precision := 0; letzte double precision := 0;
  s0 integer; m0 integer; start_ double precision; lang_ double precision; bild_ jsonb[] := '{}'; tonart boolean := false; schon text[] := '{}'; -- was es je Spur nur einmal gibt
  gab text[]; klaenge text[] := '{}'; -- schon geprüfte Instrumente. Die Wortliste ist das Teuerste hier, darum jedes nur einmal und höchstens 300 verschiedene
begin
  if p_datei is null or octet_length(p_datei) > 262144 then raise exception 'zu_gross'; end if;
  b.spuren := 0;
  foreach roh in array string_to_array(replace(ltrim(p_datei, chr(65279)), chr(13), ''), chr(10)) loop
    if roh = '' then continue; end if;
    if char_length(roh) > 16000 then raise exception 'unlesbar'; end if;
    t := string_to_array(roh, '|'); n := cardinality(t);
    if cardinality(raus) = 0 then
      if t[1] <> 'KlavierStudio' or t[2] is distinct from '1' or n <> 4 then raise exception 'unlesbar'; end if;
      bpm_ := greatest(50, least(300, klavier.zahl(t[3], 20, 400))); raus := raus || ('KlavierStudio|1|' || t[3] || '|' || p_titel); continue;
    end if;
    case t[1]
    when 'n' then
      if n <> 5 or cardinality(m_noten) = 0 then raise exception 'unlesbar'; end if;
      perform klavier.zahl(t[2], 0, 768), klavier.zahl(t[3], 0, 768), klavier.zahl(t[4], 0, 200), klavier.zahl(t[5], 1, 127);
      noten := noten + 1; if noten > 12000 then raise exception 'zu_gross'; end if;
      m_noten[cardinality(m_noten)] := m_noten[cardinality(m_noten)] + 1; druck := druck || roh;
    when 'harmonie' then
      if harmonie or n <> 2 or t[2] !~ '^([0-5]{64}|[0-5]{192})$' then raise exception 'unlesbar'; end if; harmonie := true; druck := druck || roh;
    when 'tonart' then
      if tonart or n <> 2 then raise exception 'unlesbar'; end if; tonart := true; perform klavier.zahl(t[2], 0, 11);
    when 'spur' then
      if n not in (9, 10) or n = 10 and t[10] <> '1' or b.spuren >= 16 or t[3] not in ('0', '1') then raise exception 'unlesbar'; end if;
      perform klavier.zahl(t[2], 0, 2); for i in 4..7 loop perform klavier.zahl(t[i], 0, 1); end loop;
      for i in 8..9 loop if t[i] <> '' then if not t[i] = any (klaenge) then perform klavier.klang(t[i]); klaenge := klaenge || t[i]; if cardinality(klaenge) > 300 then raise exception 'zu_gross'; end if; end if; end if; end loop;
      b.spuren := b.spuren + 1; druck := druck || ('s|' || t[8] || '|' || t[9]);
    when 'spurname' then
      if n <> 3 then raise exception 'unlesbar'; end if; s0 := klavier.zahl(t[2], 0, b.spuren - 1); if t[1] || s0 = any (schon) then raise exception 'unlesbar'; end if; schon := schon || (t[1] || s0);
      x := klavier.name(t[3], ''); if x = '' then continue; end if; roh := 'spurname|' || t[2] || '|' || x;
    when 'kurve' then
      if n < 3 or n > 402 then raise exception 'unlesbar'; end if; s0 := klavier.zahl(t[2], 0, b.spuren - 1); if t[1] || s0 = any (schon) then raise exception 'unlesbar'; end if; schon := schon || (t[1] || s0);
      for i in 3..n loop if t[i] !~ '^[^:]+:[^:]+$' then raise exception 'unlesbar'; end if; perform klavier.zahl(split_part(t[i], ':', 1), 0, 768), klavier.zahl(split_part(t[i], ':', 2), 0, 1); end loop;
    when 'muster' then
      if n <> 7 or not t[3] = any (arten) or t[4] not in ('0', '1') or cardinality(m_lang) >= 1000 then raise exception 'unlesbar'; end if;
      if t[2] !~ '^[A-Za-z0-9À-ÖØ-öø-ſ .,:!?''’„“&()+/_–-]{1,100}$' then raise exception 'unlesbar'; end if;
      d := klavier.zahl(t[5], .25, 768); if not t[6] = any (klaenge) then perform klavier.klang(t[6]); klaenge := klaenge || t[6]; if cardinality(klaenge) > 300 then raise exception 'zu_gross'; end if; end if;
      if t[3] in ('klang', 'loop') and t[6] not like '§%' then raise exception 'eigene_aufnahme'; end if;
      -- Mitgelieferte Bausteine heißen in der Kennung wie im Namen. Bei allem anderen kann die Kennung selbst erfunden sein
      x := t[2]; if not klavier.sauber(regexp_replace(x, '^p:', '')) then x := 'e' || cardinality(m_lang); end if;
      roh := concat_ws('|', 'muster', x, t[3], t[4], t[5], t[6], klavier.name(t[7], t[6]));
      m_lang := m_lang || d; m_art := m_art || (array_position(arten, t[3]) - 1); m_noten := m_noten || 0; druck := druck || concat_ws('|', 'm', t[3], t[4], t[5], t[6]);
    when 'block' then
      if n <> 6 or cardinality(m_lang) = 0 then raise exception 'unlesbar'; end if;
      s0 := klavier.zahl(t[2], 0, 15); m0 := klavier.zahl(t[3], 0, cardinality(m_lang) - 1); start_ := klavier.zahl(t[4], 0, 1536); lang_ := klavier.zahl(t[5], 0, 1536); perform klavier.zahl(t[6], -28, 28);
      if s0 >= b.spuren then raise exception 'unlesbar'; end if;
      blocks := blocks + 1; if blocks > 3000 then raise exception 'zu_gross'; end if; feinda := false;
      lang_ := least(lang_, 768 - start_); letzte := 0; druck := druck || roh;
      if lang_ >= .01 then
        ende := greatest(ende, start_ + lang_); letzte := ceil(lang_ / m_lang[m0 + 1]) * m_noten[m0 + 1]; ereignisse := ereignisse + letzte;
        if cardinality(bild_) < 240 then bild_ := bild_ || jsonb_build_array(s0, round(start_::numeric, 2), round(lang_::numeric, 2), m_art[m0 + 1]); end if;
      end if;
    when 'fein' then
      if blocks = 0 or feinda or n > 30 then raise exception 'unlesbar'; end if; feinda := true; gab := '{}'; druck := druck || roh;
      for i in 2..n loop
        x := split_part(t[i], '=', 1); if t[i] !~ '^[a-z]+=.' or x <> 'effekt' and x = any (gab) then raise exception 'unlesbar'; end if; gab := gab || x;
        if x = 'mit' then x := substr(t[i], 5); if not x = any (klaenge) then perform klavier.klang(x); klaenge := klaenge || x; if cardinality(klaenge) > 300 then raise exception 'zu_gross'; end if; end if;
        elsif x in ('laut', 'seite', 'ein', 'aus', 'hall', 'echo', 'schweben', 'farbe', 'zufall', 'wuerfel', 'dauer', 'tempo', 'ab', 'rueck') then
          d := klavier.zahl(split_part(t[i], '=', 2), -1, 1000000); if x = 'tempo' and d > 1.5 then ereignisse := ereignisse + letzte; end if;
        elsif x = 'effekt' then -- Art;von;bis;stark;Teil;Kurve
          if t[i] !~ '^effekt=(dumpf|duenn|wobble|hacken|stottern|stopp|hoch|leiern|wandern|pumpen|hall|echo|schweben|leise)(;[0-9]{1,3}([.][0-9]{1,4})?){4};[01]([.][0-9]{1,4})?:[01]([.][0-9]{1,4})?(,[01]([.][0-9]{1,4})?:[01]([.][0-9]{1,4})?)*$' then raise exception 'unlesbar'; end if;
        else raise exception 'unlesbar'; end if;
      end loop;
    when 'herkunft' then -- von welchem Song auf dem Board er abstammt. Steht danach in der Tabelle, nicht mehr in der Datei
      if n <> 2 or t[2] !~ '^[a-z0-9]{10}$' then raise exception 'unlesbar'; end if; b.von := t[2]; continue;
    when 'datei' then continue; -- schreibt das Studio nur in „Zuletzt.song“: So heißt die Datei auf dem eigenen Rechner. Geht niemanden etwas an
    else raise exception 'unlesbar';
    end case;
    raus := raus || roh;
  end loop;
  if b.spuren < 4 or not harmonie then raise exception 'unlesbar'; end if;
  ende := ceil(ende / 4 - 1e-6) * 4; b.sekunden := round(ende * 60 / coalesce(bpm_, 104)); b.bpm := round(bpm_);
  if ereignisse < 8 or b.sekunden < 4 then raise exception 'zu_kurz'; end if;
  if ereignisse > 40000 then raise exception 'zu_gross'; end if;
  b.datei := array_to_string(raus, chr(10)) || chr(10); b.bild := to_jsonb(bild_); b.abdruck := sha256(convert_to(array_to_string(druck, chr(10)), 'UTF8'));
  return b;
end $$;

-- ---------- Ergänzte Funktionen aus 0003, 0006 und 0007. Rechte bleiben beim Ersetzen erhalten ----------
-- Neu: schaut in beide Tabellen
create or replace function klavier.neue_id() returns text language plpgsql volatile set search_path = '' as $$
declare b bytea; r text; z constant text := 'bcdfghjkmnpqrstvwxz23456789'; i integer; -- ohne Selbstlaute: Es entsteht kein Wort
begin
  loop
    b := decode(replace(gen_random_uuid()::text || gen_random_uuid()::text, '-', ''), 'hex'); r := '';
    foreach i in array array[0, 1, 2, 3, 4, 5, 10, 11, 12, 13] loop r := r || substr(z, get_byte(b, i) % 27 + 1, 1); end loop;
    if not exists (select 1 from klavier.song where id = r) and not exists (select 1 from klavier.verschickt where id = r) then return r; end if;
  end loop;
end $$;

-- Neu: räumt beim Tageswechsel auch hier auf
create or replace function klavier.netz_aus(a text) returns bytea language plpgsql security definer set search_path = '' as $$
declare s bytea;
begin
  begin if family(a::inet) = 6 then a := network(set_masklen(a::inet, 64))::text; end if; exception when others then a := ''; end;
  insert into klavier.salz (tag, salz) values (current_date, sha256(convert_to(gen_random_uuid()::text || gen_random_uuid()::text, 'UTF8'))) on conflict do nothing;
  if found then delete from klavier.salz where tag < current_date; delete from klavier.hoerer where tag < current_date; update klavier.meldung set netz = null where netz is not null and tag < current_date; perform klavier.versand_raeumen(); end if;
  select salz into s from klavier.salz where tag = current_date;
  return sha256(s || convert_to(coalesce(a, ''), 'UTF8'));
end $$;
-- Neu: Verschicktes. So räumt auch der nächtliche Auftrag aus wahlweise/aufraeumen.sql mit auf, ohne dass man ihn ändern muss
create or replace function klavier.probleme_raeumen() returns void language sql security definer set search_path = '' as $$
  update klavier.problem set bild = null where bild is not null and wann < now() - interval '30 days';
  update klavier.problem set netz = null where netz is not null and tag < current_date;
  delete from klavier.problem where wann < now() - interval '180 days' or nr is null and wann < now() - interval '2 days';
  select klavier.versand_raeumen();
$$;

-- Neu: liefert auch Verschicktes und merkt sich dann, dass es noch jemand öffnet. Darum nicht mehr „stable“
create or replace function public.song_holen(p_id text) returns jsonb language plpgsql volatile security definer set search_path = '' as $$
declare v klavier.verschickt := klavier.versand_sichtbar(p_id); s klavier.song;
begin
  if v.id is not null then
    if (v.geoeffnet < current_date - 7 or not v.geholt) and current_setting('transaction_read_only') = 'off' then update klavier.verschickt set geoeffnet = current_date, geholt = true where id = v.id; end if;
    return klavier.zeige_versand(v) || jsonb_build_object('datei', v.datei);
  end if;
  s := klavier.sichtbar(p_id); return klavier.zeige(s) || jsonb_build_object('datei', s.datei);
end $$;

-- Neu: Verschicktes wird nicht gezählt
create or replace function public.song_gehoert(p_id text) returns void language plpgsql security definer set search_path = '' as $$
declare s klavier.song;
begin
  if exists (select 1 from klavier.verschickt where id = p_id) then return; end if;
  s := klavier.sichtbar(p_id); if s.konto is not distinct from auth.uid() then return; end if;
  insert into klavier.hoerer (song, netz) values (s.id, klavier.netz()) on conflict do nothing;
  if found then update klavier.song set gehoert = gehoert + 1 where id = s.id; end if;
end $$;

-- Neu: Verschicktes lässt sich genauso melden, mit denselben Grenzen
create or replace function public.song_melden(p_id text, p_grund integer) returns void language plpgsql security definer set search_path = '' as $$
declare v klavier.verschickt := klavier.versand_sichtbar(p_id); s klavier.song; k klavier.konto; nz bytea; n integer;
begin
  if v.id is null then s := klavier.sichtbar(p_id); end if;
  if p_grund is null or p_grund not between 1 and 6 then raise exception 'unlesbar'; end if;
  if auth.uid() is not null then
    k := klavier.ich(); if coalesce(v.konto, s.konto) = k.id then return; end if; perform klavier.zaehle('meldung', 20);
    if v.id is not null then insert into klavier.versand_meldung (song, konto, grund, zaehlt) values (v.id, k.id, p_grund, not k.gesperrt and k.angelegt < now() - interval '1 day') on conflict (song, konto) do nothing;
    else insert into klavier.meldung (song, konto, grund, zaehlt) values (s.id, k.id, p_grund, not k.gesperrt and k.angelegt < now() - interval '1 day') on conflict (song, konto) do update set grund = excluded.grund where excluded.grund = 6; end if;
  else
    nz := klavier.netz(); if (select count(*) from klavier.meldung where netz = nz and tag = current_date) + (select count(*) from klavier.versand_meldung where netz = nz and tag = current_date) >= 5 then raise exception 'zu_viele'; end if;
    if v.id is not null then insert into klavier.versand_meldung (song, netz, grund, zaehlt) select v.id, nz, p_grund, false where not exists (select 1 from klavier.versand_meldung where song = v.id and netz = nz);
    else insert into klavier.meldung (song, netz, grund, zaehlt) select s.id, nz, p_grund, false where not exists (select 1 from klavier.meldung where song = s.id and netz = nz); end if;
  end if;
  if v.id is not null then
    select count(*) into n from klavier.versand_meldung where song = v.id and zaehlt and offen;
    if v.status = 0 and n >= (case when v.geprueft is null then 3 else 8 end) then update klavier.verschickt set status = 1 where id = v.id; end if;
  else
    select count(*) into n from klavier.meldung where song = s.id and zaehlt and offen;
    if s.status = 0 and n >= (case when s.geprueft is null then 3 else 8 end) then update klavier.song set status = 1 where id = s.id; end if;
  end if;
end $$;

-- Neu: Gemeldetes unter den Verschickten steht mit in der Liste („verschickt“, „mit_konto“)
create or replace function public.moderation_liste() returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
  if not klavier.ist_admin() then raise exception 'nur_admin'; end if;
  return coalesce((select jsonb_agg(x.j order by x.oben desc, x.letzte desc nulls last) from (
    select klavier.zeige(s) || jsonb_build_object('status', s.status, 'geprueft', s.geprueft, 'konto_gesperrt', k.gesperrt, 'songs', (select count(*) from klavier.song x where x.konto = s.konto),
        'gruende', (select jsonb_object_agg(g.grund, g.n) from (select grund, count(*) n from klavier.meldung m where m.song = s.id and m.offen group by grund) g), 'konten', (select count(*) from klavier.meldung m where m.song = s.id and m.offen and m.zaehlt)) j,
      s.status = 1 oben, (select max(wann) from klavier.meldung m where m.song = s.id) letzte
      from klavier.song s join klavier.konto k on k.id = s.konto where s.status > 0 or exists (select 1 from klavier.meldung m where m.song = s.id and m.offen)
    union all
    select klavier.zeige_versand(s) || jsonb_build_object('status', s.status, 'geprueft', s.geprueft, 'mit_konto', s.konto is not null, 'konto_gesperrt', coalesce(k.gesperrt, false), 'songs', (select count(*) from klavier.song x where x.konto = s.konto),
        'gruende', (select jsonb_object_agg(g.grund, g.n) from (select grund, count(*) n from klavier.versand_meldung m where m.song = s.id and m.offen group by grund) g), 'konten', (select count(*) from klavier.versand_meldung m where m.song = s.id and m.offen and m.zaehlt)),
      s.status = 1, (select max(wann) from klavier.versand_meldung m where m.song = s.id)
      from klavier.verschickt s left join klavier.konto k on k.id = s.konto where s.status > 0 or exists (select 1 from klavier.versand_meldung m where m.song = s.id and m.offen)) x), '[]');
end $$;

-- Neu: entscheidet auch über Verschicktes. „aus“ gilt für den Song, nicht nur für den einen Link: Er geht danach weder aufs Board noch noch einmal hinaus. Ausgenommen die mitgelieferten, da trifft es nur diesen Link
create or replace function public.moderation_entscheiden(p_id text, p_was text) returns void language plpgsql security definer set search_path = '' as $$
declare s klavier.song; v klavier.verschickt; wem uuid; ab bytea;
begin
  if not klavier.ist_admin() then raise exception 'nur_admin'; end if;
  select * into v from klavier.verschickt where id = p_id; if v.id is null then select * into s from klavier.song where id = p_id; if not found then raise exception 'nicht_da'; end if; end if;
  wem := coalesce(v.konto, s.konto); ab := coalesce(v.abdruck, s.abdruck);
  if p_was = 'ok' then
    update klavier.song set status = 0, geprueft = now() where id = p_id; update klavier.verschickt set status = 0, geprueft = now() where id = p_id;
    delete from klavier.bekannt where abdruck = ab and was = 'gesperrt';
  elsif p_was in ('aus', 'konto_sperren') then
    if p_was = 'konto_sperren' and wem is null then raise exception 'unlesbar'; end if;
    update klavier.song set status = 2 where id = p_id; insert into klavier.bekannt values (ab, 'gesperrt') on conflict do nothing;
    update klavier.verschickt set status = 2 where id = p_id or abdruck = ab and exists (select 1 from klavier.bekannt b where b.abdruck = ab and b.was = 'gesperrt');
    if p_was = 'konto_sperren' then update klavier.konto set gesperrt = true where id = wem; end if;
  elsif p_was = 'konto_frei' then update klavier.konto set gesperrt = false where id = wem; return;
  else raise exception 'unlesbar'; end if;
  update klavier.meldung set offen = false where song = p_id; update klavier.versand_meldung set offen = false where song = p_id;
end $$;

-- Neu: verschickt
create or replace function public.konto_daten() returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich();
begin
  return jsonb_build_object('erstellt', now(), 'konto', (select jsonb_build_object('kennung', u.id, 'mail', u.email, 'angelegt', u.created_at) from auth.users u where u.id = k.id),
    'kuenstlername', case when k.name_a is null then null else jsonb_build_array(k.name_a, k.name_b, k.name_nr) end, 'regeln', k.regeln, 'gesperrt', k.gesperrt,
    'spielstaende', coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'geaendert', geaendert, 'inhalt', inhalt::jsonb)) from klavier.spielstand where konto = k.id), '[]'),
    'fruehere_spielstaende', coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'abgelegt', abgelegt, 'inhalt', inhalt::jsonb)) from klavier.spielstand_alt where konto = k.id), '[]'),
    'songs', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'titel', titel, 'wann', wann, 'sterne', sterne, 'gehoert', gehoert, 'status', status, 'von', von, 'datei', datei)) from klavier.song where konto = k.id), '[]'),
    'verschickt', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'titel', titel, 'wann', wann, 'geoeffnet', geoeffnet, 'status', status, 'von', von, 'datei', datei)) from klavier.verschickt where konto = k.id), '[]'),
    'sterne', coalesce((select jsonb_agg(jsonb_build_object('song', song, 'wann', wann)) from klavier.stern where konto = k.id), '[]'),
    'meldungen', coalesce((select jsonb_agg(jsonb_build_object('song', song, 'grund', grund, 'wann', wann)) from (select song, grund, wann from klavier.meldung where konto = k.id union all select song, grund, wann from klavier.versand_meldung where konto = k.id) x), '[]'),
    'ausgeblendet', public.konto_ausgeblendet(),
    'zaehler', coalesce((select jsonb_agg(jsonb_build_object('was', was, 'tag', tag, 'anzahl', anzahl)) from klavier.menge where konto = k.id), '[]'));
end $$;

revoke all on function klavier.versand_raeumen(), klavier.netz_grob(), klavier.marke(text, bytea, text), klavier.zeige_versand(klavier.verschickt), klavier.versand_sichtbar(text), public.song_verschicken(text, text, text), public.song_abschalten(text, text), public.song_verschickte() from public, anon, authenticated;
grant execute on function public.song_verschicken(text, text, text), public.song_abschalten(text, text) to anon, authenticated;
grant execute on function public.song_verschickte() to authenticated;
notify pgrst, 'reload schema'; -- damit Supabase die neuen Funktionen gleich kennt
commit;

-- Studio-Board: Songs als Bauplan (die .song-Datei aus dem Studio), Sterne, Meldungen, Moderation
-- Alle Tabellen sind zu. Es gibt nur die Funktionen am Ende

create table klavier.song (
  id        text primary key,
  konto     uuid not null references klavier.konto (id) on delete cascade,
  titel     text not null check (char_length(titel) between 2 and 40),
  datei     text not null check (octet_length(datei) <= 262144),
  abdruck   bytea not null unique, -- was klingt, ohne Namen und Lautstärken: Derselbe Song steht nur einmal da
  sekunden  integer not null, bpm integer not null, spuren smallint not null,
  bild      jsonb not null, -- [[Spur, Beginn, Länge, Art], …] für das kleine Bild in der Liste
  von       text references klavier.song (id) on delete set null,
  wann      timestamptz not null default now(),
  sterne    integer not null default 0,
  gewicht   real not null default 0, -- wie viel die Sterne für die Rangfolge zählen
  gehoert   integer not null default 0, -- nur Anzeige, zählt nie für die Rangfolge
  rang      double precision not null default 0,
  status    smallint not null default 0 check (status in (0, 1, 2)), -- 0 sichtbar, 1 nach Meldungen ausgeblendet, 2 von der Moderation ausgeblendet
  geprueft  timestamptz -- von der Moderation für gut befunden
);
create index song_rang on klavier.song (rang desc, id) where status = 0;
create index song_wann on klavier.song (wann desc, id) where status = 0;
create index song_konto on klavier.song (konto);
create index song_von on klavier.song (von);

create table klavier.stern (
  konto  uuid not null references klavier.konto (id) on delete cascade,
  song   text not null references klavier.song (id) on delete cascade,
  gewicht real not null, wann timestamptz not null default now(), primary key (konto, song)
);
create index stern_song on klavier.stern (song);

create table klavier.meldung (
  id     bigint generated always as identity primary key,
  song   text not null references klavier.song (id) on delete cascade,
  konto  uuid references klavier.konto (id) on delete cascade, -- leer: ohne Anmeldung gemeldet
  netz   bytea, tag date not null default current_date,
  grund  smallint not null check (grund between 1 and 5), -- 1 gemein oder unpassend, 2 persönliche Angaben, 3 geklaut, 4 Werbung oder Unsinn, 5 etwas anderes
  zaehlt boolean not null, offen boolean not null default true, wann timestamptz not null default now(),
  unique (song, konto)
);
create table klavier.hoerer (song text not null references klavier.song (id) on delete cascade, netz bytea not null, tag date not null default current_date, primary key (song, netz, tag));
create table klavier.salz (tag date primary key, salz bytea not null);
create table klavier.bekannt (abdruck bytea primary key, was text not null); -- mitgelieferte Beispielsongs und Gesperrtes
create table klavier.sperrwort (wort text primary key, teil boolean not null default false); -- teil: auch mitten im Wort
do $$ declare t text; begin foreach t in array array['song', 'stern', 'meldung', 'hoerer', 'salz', 'bekannt', 'sperrwort'] loop execute format('alter table klavier.%I enable row level security', t); end loop; end $$;

-- ---------- Texte ----------
-- Vereinheitlicht, damit „F.U.C.K“ und „Schei55e“ auffallen
create function klavier.glatt(t text) returns text language sql immutable set search_path = '' as
$$ select replace(replace(replace(replace(translate(lower(translate(t, 'ÄÖÜ', 'äöü')), '013457@$éèêáàâóòôúùûíìîç', 'oieastaseeeaaaooouuuiiic'), 'ä', 'ae'), 'ö', 'oe'), 'ü', 'ue'), 'ß', 'ss') $$;

create function klavier.sauber(t text) returns boolean language plpgsql stable set search_path = '' as $$
declare g text; v text;
begin
  if t ~* '(https?:|www\.|://|@|\.(de|com|net|org|io|gg|tv|me|info|eu|at|ch|co|app|xyz|link|ly)\M|\m(insta|instagram|tiktok|snapchat|snap|discord|whatsapp|telegram|onlyfans)\M)' then return false; end if;
  if regexp_replace(t, '[^0-9]', '', 'g') ~ '^[0-9]{6,}$' then return false; end if; -- Telefonnummern
  g := klavier.glatt(t);
  foreach v in array array[g, regexp_replace(g, '(.)\1{2,}', '\1', 'g'), regexp_replace(g, '(.)\1{2,}', '\1\1', 'g')] loop
    v := ' ' || regexp_replace(v, '[^a-z]+', ' ', 'g') || ' '; v := regexp_replace(v, '(?<= [a-z]) (?=[a-z] )', '', 'g'); -- einzelne Buchstaben gehören zusammen: „f u c k“
    -- Gesucht wird in jedem Wort für sich. Über Wortgrenzen hinweg fände man „Huf Uckermark“
    if exists (select 1 from klavier.sperrwort s where case when s.teil then position(s.wort in v) > 0 else position(' ' || s.wort || ' ' in v) > 0 end) then return false; end if;
  end loop;
  return true;
end $$;

-- Nur lateinische Buchstaben, Ziffern und ein paar Satzzeichen: kein HTML, keine Verweise, keine Zeichen, die nur so aussehen wie andere
create function klavier.titel_pruefe(t text) returns text language plpgsql stable set search_path = '' as $$
begin
  t := btrim(regexp_replace(coalesce(t, ''), '\s+', ' ', 'g'));
  if char_length(t) < 2 then raise exception 'titel_kurz'; end if;
  if char_length(t) > 40 then raise exception 'titel_lang'; end if;
  if t !~ '^[A-Za-z0-9À-ÖØ-öø-ſ .,!?''’&()+–-]+$' or t !~ '[A-Za-zÀ-ÖØ-öø-ſ]' then raise exception 'titel_zeichen'; end if;
  if not klavier.sauber(t) then raise exception 'titel_unpassend'; end if;
  return t;
end $$;

-- ---------- Die Songdatei ----------
create type klavier.songbefund as (datei text, abdruck bytea, sekunden integer, bpm integer, spuren smallint, bild jsonb, von text);

create function klavier.zahl(t text, von double precision, bis double precision) returns double precision language plpgsql immutable set search_path = '' as $$
declare d double precision;
begin
  if t is null or t !~ '^-?[0-9]{1,7}(\.[0-9]{1,6})?$' then raise exception 'unlesbar'; end if;
  d := t::double precision; if d < von - 1e-6 or d > bis + 1e-6 then raise exception 'unlesbar'; end if; return d;
end $$;

-- Ein Instrument. „~“ steht im Studio vor eigenen Aufnahmen und eigenen Klängen: Die dürfen nie mit
create function klavier.klang(t text) returns text language plpgsql stable set search_path = '' as $$
begin
  if t like '~%' then raise exception 'eigene_aufnahme'; end if;
  if t is null or t !~ '^§?[A-Za-z0-9À-ÖØ-öø-ſ .,!?''’&()+/_–-]{1,80}$' or not klavier.sauber(replace(t, '.', ' ')) then raise exception 'unlesbar'; end if;
  return t;
end $$;

-- Namen von Bausteinen und Spuren sieht jeder, der den Song im Studio öffnet. Was nicht passt, wird ersetzt
create function klavier.name(t text, sonst text) returns text language sql stable set search_path = '' as
$$ select case when t ~ '^[A-Za-z0-9À-ÖØ-öø-ſ .,:!?''’„“&()+/–-]{1,60}$' and klavier.sauber(t) then t else sonst end $$;

-- Liest die Datei Zeile für Zeile nach denselben Regeln wie Studio.Lies und baut sie neu auf. Was sie nicht kennt, lehnt sie ab: So kann nichts versteckt mitreisen
create function klavier.song_pruefe(p_datei text, p_titel text) returns klavier.songbefund language plpgsql stable set search_path = '' as $$
declare
  arten constant text[] := array['beat', 'bass', 'akkorde', 'melodie', 'eigen', 'klang', 'loop'];
  roh text; t text[]; n integer; raus text[] := '{}'; druck text[] := '{}'; b klavier.songbefund; i integer; d double precision; x text;
  bpm_ double precision; ende double precision := 0; harmonie boolean := false; feinda boolean := true;
  m_lang double precision[] := '{}'; m_art integer[] := '{}'; m_noten integer[] := '{}'; blocks integer := 0; noten integer := 0; ereignisse double precision := 0; letzte double precision := 0;
  s0 integer; m0 integer; start_ double precision; lang_ double precision; bild_ jsonb[] := '{}';
begin
  if p_datei is null or octet_length(p_datei) > 262144 then raise exception 'zu_gross'; end if;
  b.spuren := 0;
  foreach roh in array string_to_array(replace(ltrim(p_datei, chr(65279)), chr(13), ''), chr(10)) loop
    if roh = '' then continue; end if;
    if char_length(roh) > 8000 then raise exception 'unlesbar'; end if;
    t := string_to_array(roh, '|'); n := cardinality(t);
    if cardinality(raus) = 0 then
      if t[1] <> 'KlavierStudio' or t[2] is distinct from '1' or n <> 4 then raise exception 'unlesbar'; end if;
      bpm_ := greatest(50, least(300, klavier.zahl(t[3], 20, 400))); raus := raus || ('KlavierStudio|1|' || t[3] || '|' || p_titel); continue;
    end if;
    case t[1]
    when 'n' then
      if n <> 5 or cardinality(m_noten) = 0 then raise exception 'unlesbar'; end if;
      perform klavier.zahl(t[2], 0, 256), klavier.zahl(t[3], 0, 256), klavier.zahl(t[4], 0, 200), klavier.zahl(t[5], 1, 127);
      noten := noten + 1; if noten > 12000 then raise exception 'zu_gross'; end if;
      m_noten[cardinality(m_noten)] := m_noten[cardinality(m_noten)] + 1; druck := druck || roh;
    when 'harmonie' then
      if harmonie or n <> 2 or t[2] !~ '^[0-5]{64}$' then raise exception 'unlesbar'; end if; harmonie := true; druck := druck || roh;
    when 'tonart' then
      if n <> 2 then raise exception 'unlesbar'; end if; perform klavier.zahl(t[2], 0, 11);
    when 'spur' then
      if n not in (9, 10) or n = 10 and t[10] <> '1' or b.spuren >= 16 or t[3] not in ('0', '1') then raise exception 'unlesbar'; end if;
      perform klavier.zahl(t[2], 0, 2); for i in 4..7 loop perform klavier.zahl(t[i], 0, 1); end loop;
      for i in 8..9 loop if t[i] <> '' then perform klavier.klang(t[i]); end if; end loop;
      b.spuren := b.spuren + 1; druck := druck || ('s|' || t[8] || '|' || t[9]);
    when 'spurname' then
      if n <> 3 then raise exception 'unlesbar'; end if; perform klavier.zahl(t[2], 0, b.spuren - 1);
      x := klavier.name(t[3], ''); if x = '' then continue; end if; roh := 'spurname|' || t[2] || '|' || x;
    when 'kurve' then
      if n < 3 or n > 402 then raise exception 'unlesbar'; end if; perform klavier.zahl(t[2], 0, b.spuren - 1);
      for i in 3..n loop if t[i] !~ '^[^:]+:[^:]+$' then raise exception 'unlesbar'; end if; perform klavier.zahl(split_part(t[i], ':', 1), 0, 256), klavier.zahl(split_part(t[i], ':', 2), 0, 1); end loop;
    when 'muster' then
      if n <> 7 or not t[3] = any (arten) or t[4] not in ('0', '1') or cardinality(m_lang) >= 1000 then raise exception 'unlesbar'; end if;
      if t[2] !~ '^[A-Za-z0-9À-ÖØ-öø-ſ .,:!?''’„“&()+/_–-]{1,100}$' then raise exception 'unlesbar'; end if;
      d := klavier.zahl(t[5], .25, 256); perform klavier.klang(t[6]);
      if t[3] in ('klang', 'loop') and t[6] not like '§%' then raise exception 'eigene_aufnahme'; end if;
      -- Mitgelieferte Bausteine heißen in der Kennung wie im Namen. Bei allem anderen kann die Kennung selbst erfunden sein
      x := t[2]; if not klavier.sauber(regexp_replace(x, '^p:', '')) then x := 'e' || cardinality(m_lang); end if;
      roh := concat_ws('|', 'muster', x, t[3], t[4], t[5], t[6], klavier.name(t[7], t[6]));
      m_lang := m_lang || d; m_art := m_art || (array_position(arten, t[3]) - 1); m_noten := m_noten || 0; druck := druck || concat_ws('|', 'm', t[3], t[4], t[5], t[6]);
    when 'block' then
      if n <> 6 or cardinality(m_lang) = 0 then raise exception 'unlesbar'; end if;
      s0 := klavier.zahl(t[2], 0, 15); m0 := klavier.zahl(t[3], 0, cardinality(m_lang) - 1); start_ := klavier.zahl(t[4], 0, 512); lang_ := klavier.zahl(t[5], 0, 512); perform klavier.zahl(t[6], -28, 28);
      if s0 >= b.spuren then raise exception 'unlesbar'; end if;
      blocks := blocks + 1; if blocks > 3000 then raise exception 'zu_gross'; end if; feinda := false;
      lang_ := least(lang_, 256 - start_); letzte := 0; druck := druck || roh;
      if lang_ >= .01 then
        ende := greatest(ende, start_ + lang_); letzte := ceil(lang_ / m_lang[m0 + 1]) * m_noten[m0 + 1]; ereignisse := ereignisse + letzte;
        if cardinality(bild_) < 240 then bild_ := bild_ || jsonb_build_array(s0, round(start_::numeric, 2), round(lang_::numeric, 2), m_art[m0 + 1]); end if;
      end if;
    when 'fein' then
      if blocks = 0 or feinda then raise exception 'unlesbar'; end if; feinda := true; druck := druck || roh;
      for i in 2..n loop
        x := split_part(t[i], '=', 1); if t[i] !~ '^[a-z]+=.' then raise exception 'unlesbar'; end if;
        if x = 'mit' then perform klavier.klang(substr(t[i], 5));
        elsif x in ('laut', 'seite', 'ein', 'aus', 'hall', 'echo', 'schweben', 'farbe', 'zufall', 'wuerfel', 'dauer', 'tempo', 'ab', 'rueck') then
          d := klavier.zahl(split_part(t[i], '=', 2), -1, 1000000); if x = 'tempo' and d > 1.5 then ereignisse := ereignisse + letzte; end if;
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

-- ---------- Netz ohne Anmeldung ----------
-- Aus der Netzadresse wird mit einem täglich neuen Zufallswert ein Abdruck. Am nächsten Tag ist beides weg und nichts mehr zuzuordnen.
-- Die Adresse lässt sich je nach Weg zum Server fälschen. Darum hängt an diesem Abdruck nur der Anhörzähler und die Menge namenloser Meldungen, nie die Rangfolge und nie das Ausblenden
create function klavier.netz_aus(a text) returns bytea language plpgsql security definer set search_path = '' as $$
declare s bytea;
begin
  begin if family(a::inet) = 6 then a := network(set_masklen(a::inet, 64))::text; end if; exception when others then a := ''; end;
  insert into klavier.salz (tag, salz) values (current_date, sha256(convert_to(gen_random_uuid()::text || gen_random_uuid()::text, 'UTF8'))) on conflict do nothing;
  if found then delete from klavier.salz where tag < current_date; delete from klavier.hoerer where tag < current_date; update klavier.meldung set netz = null where netz is not null and tag < current_date; end if;
  select salz into s from klavier.salz where tag = current_date;
  return sha256(s || convert_to(coalesce(a, ''), 'UTF8'));
end $$;
create function klavier.netz() returns bytea language sql security definer set search_path = '' as
$$ select klavier.netz_aus(btrim(coalesce(k ->> 'cf-connecting-ip', split_part(coalesce(k ->> 'x-forwarded-for', ''), ',', 1)))) from (select coalesce(nullif(current_setting('request.headers', true), ''), '{}')::jsonb k) x $$;

-- ---------- Rangfolge ----------
-- rang = Tag der Veröffentlichung + 2 * log2(1 + Gewicht der Sterne). Verdoppeln sich die Sterne, ist das so viel wert wie zwei Tage jünger zu sein.
-- Die Zahl ändert sich nur, wenn sich die Sterne ändern, und trotzdem rutscht jeder Song mit der Zeit nach unten, weil neue oben anfangen
create function klavier.rang(wann timestamptz, gewicht real) returns double precision language sql immutable set search_path = '' as
$$ select extract(epoch from wann)::double precision / 86400 + 2 * ln(1 + greatest(gewicht, 0)) / ln(2) $$;

create function klavier.sterne_neu() returns trigger language plpgsql security definer set search_path = '' as $$
declare s text := case when tg_op = 'DELETE' then old.song else new.song end; n integer; g real;
begin
  perform 1 from klavier.song where id = s for update; if not found then return null; end if;
  select count(*), coalesce(sum(gewicht), 0) into n, g from klavier.stern where song = s;
  update klavier.song set sterne = n, gewicht = g, rang = klavier.rang(wann, g) where id = s; return null;
end $$;
create trigger sterne_neu after insert or delete on klavier.stern for each row execute function klavier.sterne_neu();

create function klavier.neue_id() returns text language plpgsql volatile set search_path = '' as $$
declare b bytea; r text; z constant text := 'bcdfghjkmnpqrstvwxz23456789'; i integer; -- ohne Selbstlaute: Es entsteht kein Wort
begin
  loop
    b := decode(replace(gen_random_uuid()::text || gen_random_uuid()::text, '-', ''), 'hex'); r := '';
    foreach i in array array[0, 1, 2, 3, 4, 5, 10, 11, 12, 13] loop r := r || substr(z, get_byte(b, i) % 27 + 1, 1); end loop;
    if not exists (select 1 from klavier.song where id = r) then return r; end if;
  end loop;
end $$;

-- So sieht ein Song nach außen aus. Nie dabei: wem er gehört
create function klavier.zeige(s klavier.song) returns jsonb language sql stable security definer set search_path = '' as $$
  select jsonb_build_object('id', s.id, 'titel', s.titel, 'name', (select jsonb_build_array(k.name_a, k.name_b, k.name_nr) from klavier.konto k where k.id = s.konto), 'sekunden', s.sekunden, 'bpm', s.bpm, 'spuren', s.spuren, 'bild', s.bild,
    'wann', s.wann, 'sterne', s.sterne, 'gehoert', s.gehoert, 'meiner', s.konto is not distinct from auth.uid() and auth.uid() is not null,
    'gesternt', exists (select 1 from klavier.stern x where x.song = s.id and x.konto = auth.uid()),
    'von', (select jsonb_build_object('id', o.id, 'titel', o.titel, 'name', jsonb_build_array(k.name_a, k.name_b, k.name_nr)) from klavier.song o join klavier.konto k on k.id = o.konto where o.id = s.von and o.status = 0 and not k.gesperrt))
    || case when s.konto = auth.uid() then jsonb_build_object('status', s.status) else '{}' end $$;

create function klavier.sichtbar(p_id text) returns klavier.song language plpgsql stable security definer set search_path = '' as $$
declare s klavier.song;
begin
  select x.* into s from klavier.song x join klavier.konto k on k.id = x.konto where x.id = p_id and (x.status = 0 and not k.gesperrt or x.konto = auth.uid() or klavier.ist_admin());
  if not found then raise exception 'nicht_da'; end if; return s;
end $$;

-- ---------- Was der Browser aufrufen darf ----------
-- p_art: beliebt, neu, meine. p_nach: Kennung des letzten Songs der Seite davor
create function public.song_liste(p_art text default 'beliebt', p_suche text default '', p_nach text default null) returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare a klavier.song; m text; r jsonb;
begin
  m := '%' || replace(replace(replace(left(btrim(coalesce(p_suche, '')), 40), '\', '\\'), '%', '\%'), '_', '\_') || '%';
  if p_nach is not null then select * into a from klavier.song where id = p_nach; if not found then return '[]'; end if; end if;
  if p_art = 'meine' then
    if auth.uid() is null then raise exception 'anmelden'; end if;
    select jsonb_agg(klavier.zeige(s) order by s.wann desc) into r from klavier.song s where s.konto = auth.uid() and s.titel ilike m;
  elsif p_art = 'neu' then
    select jsonb_agg(klavier.zeige(s) order by s.wann desc, s.id) into r from (select x.* from klavier.song x join klavier.konto k on k.id = x.konto and not k.gesperrt
      where x.status = 0 and x.titel ilike m and (p_nach is null or x.wann < a.wann or x.wann = a.wann and x.id > a.id) order by x.wann desc, x.id limit 24) s;
  elsif p_art = 'beliebt' then
    select jsonb_agg(klavier.zeige(s) order by s.rang desc, s.id) into r from (select x.* from klavier.song x join klavier.konto k on k.id = x.konto and not k.gesperrt
      where x.status = 0 and x.titel ilike m and (p_nach is null or x.rang < a.rang or x.rang = a.rang and x.id > a.id) order by x.rang desc, x.id limit 24) s;
  else raise exception 'unlesbar'; end if;
  return coalesce(r, '[]');
end $$;

create function public.song_holen(p_id text) returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare s klavier.song := klavier.sichtbar(p_id);
begin return klavier.zeige(s) || jsonb_build_object('datei', s.datei); end $$;

-- Zählt je Song, Netz und Tag höchstens einmal
create function public.song_gehoert(p_id text) returns void language plpgsql security definer set search_path = '' as $$
declare s klavier.song := klavier.sichtbar(p_id);
begin
  if s.konto is not distinct from auth.uid() then return; end if;
  insert into klavier.hoerer (song, netz) values (s.id, klavier.netz()) on conflict do nothing;
  if found then update klavier.song set gehoert = gehoert + 1 where id = s.id; end if;
end $$;

create function public.song_veroeffentlichen(p_titel text, p_datei text, p_regeln integer default 0) returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich(); b klavier.songbefund; ti text; neu text; s klavier.song;
begin
  if k.gesperrt then raise exception 'gesperrt'; end if;
  if k.name_a is null then raise exception 'name_fehlt'; end if;
  if greatest(k.regeln, coalesce(p_regeln, 0)) < 1 then raise exception 'regeln'; end if;
  perform klavier.zaehle('song', 5);
  if (select count(*) from klavier.song where konto = k.id) >= 100 then raise exception 'zu_viele'; end if;
  ti := klavier.titel_pruefe(p_titel); b := klavier.song_pruefe(p_datei, ti);
  if exists (select 1 from klavier.bekannt where abdruck = b.abdruck) then raise exception 'beispielsong'; end if;
  if exists (select 1 from klavier.song where abdruck = b.abdruck) then raise exception 'schon_da'; end if;
  if b.von is not null and not exists (select 1 from klavier.song where id = b.von and status = 0) then b.von := null; end if;
  neu := klavier.neue_id();
  begin
    insert into klavier.song (id, konto, titel, datei, abdruck, sekunden, bpm, spuren, bild, von, rang) values (neu, k.id, ti, b.datei, b.abdruck, b.sekunden, b.bpm, b.spuren, b.bild, b.von, klavier.rang(now(), 0)) returning * into s;
  exception when unique_violation then raise exception 'schon_da'; end;
  if k.regeln < p_regeln then update klavier.konto set regeln = 1 where id = k.id; end if;
  return klavier.zeige(s);
end $$;

-- Zurückziehen löscht wirklich, samt Sternen. Abwandlungen von anderen bleiben, der Hinweis aufs Original verschwindet
create function public.song_zurueckziehen(p_id text) returns void language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich();
begin delete from klavier.song where id = p_id and konto = k.id; if not found then raise exception 'nicht_da'; end if; end $$;

-- Ein Stern je Konto und Song (Primärschlüssel). Weniger zählen für die Rangfolge: Sterne von Konten, die noch keinen Tag alt sind, und ab dem vierten Stern für dieselbe Person. Angezeigt wird jeder
create function public.stern_setzen(p_id text, p_an boolean) returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich(); s klavier.song := klavier.sichtbar(p_id); g real := 1; n integer;
begin
  if k.gesperrt then raise exception 'gesperrt'; end if;
  if s.konto = k.id then raise exception 'eigener'; end if;
  if p_an then
    if not exists (select 1 from klavier.stern where konto = k.id and song = s.id) then
      perform klavier.zaehle('stern', 100);
      if k.angelegt > now() - interval '1 day' then g := g * 0.3; end if;
      if (select count(*) from klavier.stern x join klavier.song o on o.id = x.song where x.konto = k.id and o.konto = s.konto) >= 3 then g := g * 0.3; end if;
      insert into klavier.stern (konto, song, gewicht) values (k.id, s.id, g) on conflict do nothing;
    end if;
  else delete from klavier.stern where konto = k.id and song = s.id; end if;
  select sterne into n from klavier.song where id = s.id;
  return jsonb_build_object('sterne', n, 'gesternt', coalesce(p_an, false));
end $$;

-- Melden darf jeder. Zum Ausblenden zählen nur Meldungen verschiedener Konten, die mindestens einen Tag alt sind: drei, nach einer Prüfung durch die Moderation acht neue
create function public.song_melden(p_id text, p_grund integer) returns void language plpgsql security definer set search_path = '' as $$
declare s klavier.song := klavier.sichtbar(p_id); k klavier.konto; nz bytea; n integer;
begin
  if p_grund is null or p_grund not between 1 and 5 then raise exception 'unlesbar'; end if;
  if auth.uid() is not null then
    k := klavier.ich(); if s.konto = k.id then return; end if; perform klavier.zaehle('meldung', 20);
    insert into klavier.meldung (song, konto, grund, zaehlt) values (s.id, k.id, p_grund, not k.gesperrt and k.angelegt < now() - interval '1 day') on conflict (song, konto) do nothing;
  else
    nz := klavier.netz(); if (select count(*) from klavier.meldung where netz = nz and tag = current_date) >= 5 then raise exception 'zu_viele'; end if;
    insert into klavier.meldung (song, netz, grund, zaehlt) select s.id, nz, p_grund, false where not exists (select 1 from klavier.meldung where song = s.id and netz = nz);
  end if;
  select count(*) into n from klavier.meldung where song = s.id and zaehlt and offen;
  if s.status = 0 and n >= (case when s.geprueft is null then 3 else 8 end) then update klavier.song set status = 1 where id = s.id; end if;
end $$;

create function public.moderation_liste() returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
  if not klavier.ist_admin() then raise exception 'nur_admin'; end if;
  return coalesce((select jsonb_agg(klavier.zeige(s) || jsonb_build_object('status', s.status, 'geprueft', s.geprueft, 'konto_gesperrt', k.gesperrt, 'songs', (select count(*) from klavier.song x where x.konto = s.konto),
      'gruende', (select jsonb_object_agg(g.grund, g.n) from (select grund, count(*) n from klavier.meldung m where m.song = s.id and m.offen group by grund) g), 'konten', (select count(*) from klavier.meldung m where m.song = s.id and m.offen and m.zaehlt))
      order by s.status = 1 desc, (select max(wann) from klavier.meldung m where m.song = s.id) desc nulls last)
    from klavier.song s join klavier.konto k on k.id = s.konto where s.status > 0 or exists (select 1 from klavier.meldung m where m.song = s.id and m.offen)), '[]');
end $$;

-- p_was: ok (wieder zeigen), aus (ausblenden, derselbe Song kommt auch nicht noch einmal), konto_sperren, konto_frei
create function public.moderation_entscheiden(p_id text, p_was text) returns void language plpgsql security definer set search_path = '' as $$
declare s klavier.song;
begin
  if not klavier.ist_admin() then raise exception 'nur_admin'; end if;
  select * into s from klavier.song where id = p_id; if not found then raise exception 'nicht_da'; end if;
  if p_was = 'ok' then update klavier.song set status = 0, geprueft = now() where id = p_id; delete from klavier.bekannt where abdruck = s.abdruck and was = 'gesperrt';
  elsif p_was in ('aus', 'konto_sperren') then
    update klavier.song set status = 2 where id = p_id; insert into klavier.bekannt values (s.abdruck, 'gesperrt') on conflict do nothing;
    if p_was = 'konto_sperren' then update klavier.konto set gesperrt = true where id = s.konto; end if;
  elsif p_was = 'konto_frei' then update klavier.konto set gesperrt = false where id = s.konto; return;
  else raise exception 'unlesbar'; end if;
  update klavier.meldung set offen = false where song = p_id;
end $$;

-- ---------- Das eigene Konto ----------
create function public.konto_ich() returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich();
begin return jsonb_build_object('name', case when k.name_a is null then null else jsonb_build_array(k.name_a, k.name_b, k.name_nr) end, 'regeln', k.regeln, 'gesperrt', k.gesperrt, 'admin', klavier.ist_admin(), 'songs', (select count(*) from klavier.song where konto = k.id)); end $$;

-- Die Nummer vergibt der Server, damit jeder Name nur einmal vorkommt: erst ohne, dann mit Zahl
create function public.konto_name(p_a integer, p_b integer) returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich(); nr integer := 0;
begin
  if k.gesperrt then raise exception 'gesperrt'; end if;
  if p_a is null or p_b is null or p_a not between 0 and 47 or p_b not between 0 and 47 then raise exception 'unlesbar'; end if;
  if k.name_a = p_a and k.name_b = p_b then return jsonb_build_array(p_a, p_b, k.name_nr); end if;
  perform klavier.zaehle('name', 5);
  for i in 1..60 loop
    begin update klavier.konto set name_a = p_a, name_b = p_b, name_nr = nr where id = k.id; return jsonb_build_array(p_a, p_b, nr);
    exception when unique_violation then nr := 2 + floor(random() * case when i < 20 then 98 else 998 end)::integer; end;
  end loop; raise exception 'nochmal';
end $$;

-- Alles, was hier über einen gespeichert ist, zum Mitnehmen
create function public.konto_daten() returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich();
begin
  return jsonb_build_object('erstellt', now(), 'konto', (select jsonb_build_object('kennung', u.id, 'mail', u.email, 'angelegt', u.created_at) from auth.users u where u.id = k.id),
    'kuenstlername', case when k.name_a is null then null else jsonb_build_array(k.name_a, k.name_b, k.name_nr) end, 'regeln', k.regeln, 'gesperrt', k.gesperrt,
    'spielstaende', coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'geaendert', geaendert, 'inhalt', inhalt::jsonb)) from klavier.spielstand where konto = k.id), '[]'),
    'fruehere_spielstaende', coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'abgelegt', abgelegt, 'inhalt', inhalt::jsonb)) from klavier.spielstand_alt where konto = k.id), '[]'),
    'songs', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'titel', titel, 'wann', wann, 'sterne', sterne, 'gehoert', gehoert, 'status', status, 'von', von, 'datei', datei)) from klavier.song where konto = k.id), '[]'),
    'sterne', coalesce((select jsonb_agg(jsonb_build_object('song', song, 'wann', wann)) from klavier.stern where konto = k.id), '[]'),
    'meldungen', coalesce((select jsonb_agg(jsonb_build_object('song', song, 'grund', grund, 'wann', wann)) from klavier.meldung where konto = k.id), '[]'),
    'zaehler', coalesce((select jsonb_agg(jsonb_build_object('was', was, 'tag', tag, 'anzahl', anzahl)) from klavier.menge where konto = k.id), '[]'));
end $$;

-- Löscht nur das eigene Konto, es gibt absichtlich keine Kennung als Angabe. Alles andere hängt daran und geht mit
create function public.konto_loeschen(p_sicher text) returns void language plpgsql security definer set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if; if p_sicher is distinct from 'loeschen' then raise exception 'unlesbar'; end if;
  delete from auth.users where id = auth.uid();
end $$;

-- ---------- Rechte: erst alles zu, dann einzeln auf ----------
do $$ declare f record; begin
  for f in select p.oid::regprocedure s, n.nspname, p.proname from pg_proc p join pg_namespace n on n.oid = p.pronamespace
    where n.nspname = 'klavier' or n.nspname = 'public' and (p.proname ~ '^(song|stern|moderation|konto)_') loop
    execute format('revoke all on function %s from public, anon, authenticated', f.s);
    if f.nspname = 'public' then execute format('grant execute on function %s to authenticated', f.s); end if;
  end loop; end $$;
grant execute on function klavier.zaehle(text, integer) to authenticated;
grant execute on function public.song_liste(text, text, text), public.song_holen(text), public.song_gehoert(text), public.song_melden(text, integer) to anon;

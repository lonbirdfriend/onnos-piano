-- Onnos Klavier: Grundlage. Konten, Mengenbegrenzung, kleine Helfer
--
-- Zwei Schemas:
--   klavier  alle Tabellen und inneren Helfer. Dieses Schema NIE unter „Exposed schemas“ eintragen, dann ist keine Tabelle über REST erreichbar
--   public   nur die Funktionen, die der Browser aufrufen darf. Jede prüft selbst, wer fragt (auth.uid())
-- Fehler kommen als kurzes Schlüsselwort zurück (z. B. „zu_viele“). Die Texte dazu stehen in konto/texte.js

create schema if not exists klavier;
revoke all on schema klavier from public;
grant usage on schema klavier to authenticated; -- nur für den Spielstand, siehe 0002

create table klavier.konto (
  id        uuid primary key references auth.users (id) on delete cascade,
  angelegt  timestamptz not null default now(),
  -- Der Künstlername besteht aus Nummern in zwei Wortlisten (konto/namen.js), nie aus freiem Text
  name_a    smallint check (name_a between 0 and 47),
  name_b    smallint check (name_b between 0 and 47),
  name_nr   smallint not null default 0 check (name_nr between 0 and 999),
  regeln    smallint not null default 0, -- welcher Fassung der Regeln zugestimmt wurde
  gesperrt  boolean not null default false,
  check ((name_a is null) = (name_b is null)),
  unique (name_a, name_b, name_nr)
);
create table klavier.admin (konto uuid primary key references auth.users (id) on delete cascade);
-- Wer heute wie oft was getan hat. Nach zwei Tagen ist es weg
create table klavier.menge (
  konto  uuid not null references auth.users (id) on delete cascade,
  was    text not null, tag date not null default current_date, anzahl integer not null default 1,
  primary key (konto, was, tag)
);
alter table klavier.konto enable row level security;
alter table klavier.admin enable row level security;
alter table klavier.menge enable row level security;
-- Keine Regeln und keine Rechte: An diese Tabellen kommen nur die Funktionen heran

-- Wer fragt? Ohne Konto: Fehler. Beim ersten Mal entsteht die Zeile in klavier.konto
create function klavier.ich() returns klavier.konto language plpgsql security definer set search_path = '' as $$
declare k klavier.konto; wer uuid := auth.uid();
begin
  if wer is null or coalesce(nullif(current_setting('request.jwt.claims', true), '')::jsonb ->> 'is_anonymous', 'false') = 'true' then raise exception 'anmelden'; end if;
  select * into k from klavier.konto where id = wer;
  if not found then
    insert into klavier.konto (id, angelegt) select u.id, coalesce(u.created_at, now()) from auth.users u where u.id = wer on conflict (id) do nothing;
    select * into k from klavier.konto where id = wer;
    if not found then raise exception 'anmelden'; end if; -- das Konto gibt es nicht mehr, der Ausweis läuft nur noch ab
  end if;
  return k;
end $$;

create function klavier.ist_admin() returns boolean language sql stable security definer set search_path = '' as
$$ select exists (select 1 from klavier.admin where konto = auth.uid()) $$;

-- Zählt mit und bricht ab, wenn es heute genug ist
create function klavier.zaehle(was_ text, hoechstens integer) returns void language plpgsql security definer set search_path = '' as $$
declare n integer; wer uuid := auth.uid();
begin
  if wer is null then raise exception 'anmelden'; end if;
  insert into klavier.menge as m (konto, was, tag) values (wer, was_, current_date)
    on conflict (konto, was, tag) do update set anzahl = m.anzahl + 1 returning anzahl into n;
  if n > hoechstens then raise exception 'zu_viele'; end if;
  if n = 1 then delete from klavier.menge where konto = wer and tag < current_date - 1; end if;
end $$;

revoke all on function klavier.ich(), klavier.ist_admin(), klavier.zaehle(text, integer) from public;
grant execute on function klavier.zaehle(text, integer) to authenticated; -- der Spielstand läuft mit den Rechten des Aufrufers

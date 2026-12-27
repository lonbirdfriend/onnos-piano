-- Künstler ausblenden: Wer jemanden ausblendet, sieht dessen Songs nicht mehr. Der andere erfährt davon nichts. Dazu Meldegrund 6: nicht der Song, der Mensch dahinter.
-- Verlangt von Apple (Richtlinie 1.2) und Google (Nutzerinhalte) für alles, wo Leute etwas zeigen können. Ohne diese Datei läuft alles weiter, dann merkt sich nur das Gerät, wer ausgeblendet ist
begin; -- alles oder nichts
do $$ begin if to_regclass('klavier.ausgeblendet') is not null then raise exception '0007 ist hier schon gelaufen. Nichts geändert'; end if; end $$;
create table klavier.ausgeblendet (
  nr    bigint generated always as identity unique, -- damit lässt es sich zurücknehmen, ohne je eine Kontokennung nach außen zu geben
  konto uuid not null references klavier.konto (id) on delete cascade,
  wen   uuid not null references klavier.konto (id) on delete cascade,
  wann  timestamptz not null default now(),
  primary key (konto, wen), check (konto <> wen)
);
create index ausgeblendet_wen on klavier.ausgeblendet (wen);
alter table klavier.ausgeblendet enable row level security;
alter table klavier.meldung drop constraint meldung_grund_check, add constraint meldung_grund_check check (grund between 1 and 6);

create function klavier.weg(wen_ uuid) returns boolean language sql stable security definer set search_path = '' as
$$ select auth.uid() is not null and exists (select 1 from klavier.ausgeblendet where konto = auth.uid() and wen = wen_) $$;

create function public.konto_ausgeblendet() returns jsonb language plpgsql stable security definer set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  return coalesce((select jsonb_agg(jsonb_build_object('nr', a.nr, 'name', jsonb_build_array(k.name_a, k.name_b, k.name_nr)) order by a.nr) from klavier.ausgeblendet a join klavier.konto k on k.id = a.wen where a.konto = auth.uid()), '[]');
end $$;

-- Angegeben wird ein Song, denn wem er gehört, weiß draußen niemand
create function public.konto_ausblenden(p_id text) returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich(); s klavier.song := klavier.sichtbar(p_id);
begin
  if s.konto = k.id then raise exception 'eigener'; end if;
  if not klavier.weg(s.konto) then perform klavier.zaehle('ausblenden', 100); insert into klavier.ausgeblendet (konto, wen) values (k.id, s.konto) on conflict do nothing; end if;
  return public.konto_ausgeblendet();
end $$;

create function public.konto_wieder_zeigen(p_nr bigint) returns void language plpgsql security definer set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if; delete from klavier.ausgeblendet where nr = p_nr and konto = auth.uid();
end $$;

-- ---------- Drei Funktionen aus 0003, je um eine Kleinigkeit ergänzt. Rechte bleiben beim Ersetzen erhalten ----------
-- Neu: Ausgeblendete fehlen
create or replace function public.song_liste(p_art text default 'beliebt', p_suche text default '', p_nach text default null) returns jsonb language plpgsql stable security definer set search_path = '' as $$
declare a klavier.song; m text; r jsonb;
begin
  m := '%' || replace(replace(replace(left(btrim(coalesce(p_suche, '')), 40), '\', '\\'), '%', '\%'), '_', '\_') || '%';
  if p_nach is not null then select * into a from klavier.song where id = p_nach; if not found then return '[]'; end if; end if;
  if p_art = 'meine' then
    if auth.uid() is null then raise exception 'anmelden'; end if;
    select jsonb_agg(klavier.zeige(s) order by s.wann desc) into r from klavier.song s where s.konto = auth.uid() and s.titel ilike m;
  elsif p_art = 'neu' then
    select jsonb_agg(klavier.zeige(s) order by s.wann desc, s.id) into r from (select x.* from klavier.song x join klavier.konto k on k.id = x.konto and not k.gesperrt and not klavier.weg(x.konto)
      where x.status = 0 and x.titel ilike m and (p_nach is null or x.wann < a.wann or x.wann = a.wann and x.id > a.id) order by x.wann desc, x.id limit 24) s;
  elsif p_art = 'beliebt' then
    select jsonb_agg(klavier.zeige(s) order by s.rang desc, s.id) into r from (select x.* from klavier.song x join klavier.konto k on k.id = x.konto and not k.gesperrt and not klavier.weg(x.konto)
      where x.status = 0 and x.titel ilike m and (p_nach is null or x.rang < a.rang or x.rang = a.rang and x.id > a.id) order by x.rang desc, x.id limit 24) s;
  else raise exception 'unlesbar'; end if;
  return coalesce(r, '[]');
end $$;

-- Neu: Grund 6. Wer schon den Song gemeldet hat und dann den Künstler meint, hebt seine Meldung an
create or replace function public.song_melden(p_id text, p_grund integer) returns void language plpgsql security definer set search_path = '' as $$
declare s klavier.song := klavier.sichtbar(p_id); k klavier.konto; nz bytea; n integer;
begin
  if p_grund is null or p_grund not between 1 and 6 then raise exception 'unlesbar'; end if;
  if auth.uid() is not null then
    k := klavier.ich(); if s.konto = k.id then return; end if; perform klavier.zaehle('meldung', 20);
    insert into klavier.meldung (song, konto, grund, zaehlt) values (s.id, k.id, p_grund, not k.gesperrt and k.angelegt < now() - interval '1 day') on conflict (song, konto) do update set grund = excluded.grund where excluded.grund = 6;
  else
    nz := klavier.netz(); if (select count(*) from klavier.meldung where netz = nz and tag = current_date) >= 5 then raise exception 'zu_viele'; end if;
    insert into klavier.meldung (song, netz, grund, zaehlt) select s.id, nz, p_grund, false where not exists (select 1 from klavier.meldung where song = s.id and netz = nz);
  end if;
  select count(*) into n from klavier.meldung where song = s.id and zaehlt and offen;
  if s.status = 0 and n >= (case when s.geprueft is null then 3 else 8 end) then update klavier.song set status = 1 where id = s.id; end if;
end $$;

-- Neu: ausgeblendet
create or replace function public.konto_daten() returns jsonb language plpgsql security definer set search_path = '' as $$
declare k klavier.konto := klavier.ich();
begin
  return jsonb_build_object('erstellt', now(), 'konto', (select jsonb_build_object('kennung', u.id, 'mail', u.email, 'angelegt', u.created_at) from auth.users u where u.id = k.id),
    'kuenstlername', case when k.name_a is null then null else jsonb_build_array(k.name_a, k.name_b, k.name_nr) end, 'regeln', k.regeln, 'gesperrt', k.gesperrt,
    'spielstaende', coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'geaendert', geaendert, 'inhalt', inhalt::jsonb)) from klavier.spielstand where konto = k.id), '[]'),
    'fruehere_spielstaende', coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'abgelegt', abgelegt, 'inhalt', inhalt::jsonb)) from klavier.spielstand_alt where konto = k.id), '[]'),
    'songs', coalesce((select jsonb_agg(jsonb_build_object('id', id, 'titel', titel, 'wann', wann, 'sterne', sterne, 'gehoert', gehoert, 'status', status, 'von', von, 'datei', datei)) from klavier.song where konto = k.id), '[]'),
    'sterne', coalesce((select jsonb_agg(jsonb_build_object('song', song, 'wann', wann)) from klavier.stern where konto = k.id), '[]'),
    'meldungen', coalesce((select jsonb_agg(jsonb_build_object('song', song, 'grund', grund, 'wann', wann)) from klavier.meldung where konto = k.id), '[]'),
    'ausgeblendet', public.konto_ausgeblendet(),
    'zaehler', coalesce((select jsonb_agg(jsonb_build_object('was', was, 'tag', tag, 'anzahl', anzahl)) from klavier.menge where konto = k.id), '[]'));
end $$;

revoke all on function klavier.weg(uuid), public.konto_ausgeblendet(), public.konto_ausblenden(text), public.konto_wieder_zeigen(bigint) from public, anon, authenticated;
grant execute on function public.konto_ausgeblendet(), public.konto_ausblenden(text), public.konto_wieder_zeigen(bigint) to authenticated;
notify pgrst, 'reload schema'; -- damit Supabase die neuen Funktionen gleich kennt
commit;

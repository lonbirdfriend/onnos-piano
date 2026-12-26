-- Spielstände in der Cloud. Jeder sieht nur seine eigenen: Diese Funktionen laufen mit den Rechten des Aufrufers, und die Zeilenregeln gelten zusätzlich.
-- Überschreiben geht nur, wer die Fassungsnummer kennt, die gerade gilt. Sonst kommt der fremde Stand zurück und der Browser führt beide zusammen (konto/zusammen.js)

create table klavier.spielstand (
  konto     uuid not null default auth.uid() references auth.users (id) on delete cascade,
  fach      text not null check (fach ~ '^[a-z0-9-]{1,40}$'),
  fassung   integer not null default 1,
  inhalt    text not null check (octet_length(inhalt) between 2 and 1000000),
  geaendert timestamptz not null default now(),
  primary key (konto, fach)
);
-- Ältere Fassungen, falls doch einmal etwas schiefgeht: höchstens eine je Stunde, höchstens sechs, höchstens 90 Tage alt
create table klavier.spielstand_alt (
  konto     uuid not null references auth.users (id) on delete cascade,
  fach      text not null, fassung integer not null, inhalt text not null,
  abgelegt  timestamptz not null default now(),
  primary key (konto, fach, abgelegt, fassung)
);
alter table klavier.spielstand enable row level security;
alter table klavier.spielstand_alt enable row level security;
create policy eigene on klavier.spielstand for all to authenticated using (konto = (select auth.uid())) with check (konto = (select auth.uid()));
create policy eigene on klavier.spielstand_alt for select to authenticated using (konto = (select auth.uid()));
grant select, insert, update, delete on klavier.spielstand to authenticated;
grant select on klavier.spielstand_alt to authenticated;

create function klavier.stand_aufheben() returns trigger language plpgsql security definer set search_path = '' as $$
declare letzte timestamptz; nimm boolean;
begin
  select max(abgelegt) into letzte from klavier.spielstand_alt where konto = old.konto and fach = old.fach;
  nimm := tg_op = 'DELETE' or letzte is null or letzte < now() - interval '1 hour' or octet_length(new.inhalt) < octet_length(old.inhalt) * 0.7
    or new.inhalt::jsonb -> 'epoche' is distinct from old.inhalt::jsonb -> 'epoche'; -- wird er plötzlich viel kleiner oder fängt jemand von vorn an, erst recht
  -- Verschwindet gerade das ganze Konto, bleibt nichts zurück
  if nimm and exists (select 1 from auth.users where id = old.konto) then
    insert into klavier.spielstand_alt (konto, fach, fassung, inhalt) values (old.konto, old.fach, old.fassung, old.inhalt) on conflict do nothing;
    delete from klavier.spielstand_alt a where a.konto = old.konto and (a.abgelegt < now() - interval '90 days'
      or a.fach = old.fach and a.ctid not in (select b.ctid from klavier.spielstand_alt b where b.konto = old.konto and b.fach = old.fach order by b.abgelegt desc limit 6));
  end if;
  return case when tg_op = 'DELETE' then old else new end;
end $$;
revoke all on function klavier.stand_aufheben() from public;
create trigger aufheben before update or delete on klavier.spielstand for each row execute function klavier.stand_aufheben();

create function public.stand_liste() returns jsonb language plpgsql stable security invoker set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  return coalesce((select jsonb_agg(jsonb_build_object('fach', fach, 'fassung', fassung, 'geaendert', geaendert, 'groesse', octet_length(inhalt)) order by fach) from klavier.spielstand where konto = auth.uid()), '[]');
end $$;

create function public.stand_laden(p_fach text) returns jsonb language plpgsql stable security invoker set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  return (select jsonb_build_object('fach', fach, 'fassung', fassung, 'geaendert', geaendert, 'inhalt', inhalt) from klavier.spielstand where konto = auth.uid() and fach = p_fach);
end $$;

-- p_erwartet: die Fassung, auf der der neue Inhalt aufbaut, 0 = es gab noch keine
create function public.stand_speichern(p_fach text, p_erwartet integer, p_inhalt text) returns jsonb language plpgsql security invoker set search_path = '' as $$
declare n integer; j jsonb;
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  if p_fach is null or p_fach !~ '^[a-z0-9-]{1,40}$' or p_inhalt is null or p_erwartet is null then raise exception 'unlesbar'; end if;
  if octet_length(p_inhalt) > 1000000 then raise exception 'zu_gross'; end if;
  begin j := p_inhalt::jsonb; exception when others then raise exception 'unlesbar'; end;
  if jsonb_typeof(j) <> 'object' or j ->> 'format' is distinct from '1' or jsonb_typeof(j -> 'stand') is distinct from 'object' then raise exception 'unlesbar'; end if;
  perform klavier.zaehle('stand', 2000);
  if p_erwartet = 0 then
    if (select count(*) from klavier.spielstand where konto = auth.uid() and fach <> p_fach) >= 6 then raise exception 'zu_viele_staende'; end if;
    insert into klavier.spielstand (konto, fach, inhalt) values (auth.uid(), p_fach, p_inhalt) on conflict do nothing returning fassung into n;
  else
    update klavier.spielstand set inhalt = p_inhalt, fassung = fassung + 1, geaendert = now() where konto = auth.uid() and fach = p_fach and fassung = p_erwartet returning fassung into n;
  end if;
  if n is not null then return jsonb_build_object('ok', true, 'fassung', n); end if;
  -- Jemand war schneller, oder das Fach gibt es nicht mehr (dann fassung 0)
  return jsonb_build_object('ok', false) || coalesce(public.stand_laden(p_fach), jsonb_build_object('fach', p_fach, 'fassung', 0));
end $$;

create function public.stand_loeschen(p_fach text) returns void language plpgsql security invoker set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  delete from klavier.spielstand where konto = auth.uid() and fach = p_fach;
end $$;

create function public.stand_frueher(p_fach text) returns jsonb language plpgsql stable security invoker set search_path = '' as $$
begin
  if auth.uid() is null then raise exception 'anmelden'; end if;
  return coalesce((select jsonb_agg(jsonb_build_object('abgelegt', abgelegt, 'fassung', fassung, 'inhalt', inhalt) order by abgelegt desc) from klavier.spielstand_alt where konto = auth.uid() and fach = p_fach), '[]');
end $$;

revoke all on function public.stand_liste(), public.stand_laden(text), public.stand_speichern(text, integer, text), public.stand_loeschen(text), public.stand_frueher(text) from public, anon, authenticated;
grant execute on function public.stand_liste(), public.stand_laden(text), public.stand_speichern(text, integer, text), public.stand_loeschen(text), public.stand_frueher(text) to authenticated;

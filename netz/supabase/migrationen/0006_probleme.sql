-- „Problem melden“: Mengenbegrenzung, Doppelte erkennen, Bilder aufheben. Der Text selbst steht nur im GitHub-Issue, hier nicht
--
-- Das Bild kommt absichtlich nicht ins Issue: Das Repo ist öffentlich, und eine „nicht erratbare“ Adresse, die in einem öffentlichen Issue steht, ist öffentlich. GitHub behielte außerdem
-- eine Kopie im eigenen Bildspeicher, auch wenn wir längst gelöscht haben. Darum liegt das Bild hier, zu sehen nur für Admins auf der Konto-Seite, und nach 30 Tagen ist es weg.
--
-- Zugang: Die Vercel-Funktion (netz/api/melden.mjs) weist sich mit einem eigenen Schlüssel aus, der nur diese beiden Aufrufe kann. Der allmächtige Service-Schlüssel wird nirgends gebraucht.
-- Schlüssel erzeugen, im SQL-Editor:  select klavier.melde_schluessel_neu();   Er wird nur einmal gezeigt, gespeichert ist sein Abdruck. Noch einmal ausführen macht den alten ungültig

create table klavier.melde_schluessel (eins boolean primary key default true check (eins), abdruck bytea not null);
create table klavier.problem (
  id       text primary key default replace(gen_random_uuid()::text, '-', ''),
  kennung  uuid not null unique, -- vom Absender gewürfelt: Schickt er dasselbe noch einmal, weil die Antwort verloren ging, wird daraus kein zweites Issue
  wann     timestamptz not null default now(), tag date not null default current_date,
  netz     bytea,                -- täglich gesalzener Abdruck, am nächsten Tag leer
  worte    integer[] not null, seite text not null,
  nr       integer, mal integer not null default 1, -- Nummer des Issues und wie oft es gemeldet wurde
  bild     bytea check (octet_length(bild) <= 750000)
);
create index problem_tag on klavier.problem (tag); create index problem_wann on klavier.problem (wann desc);
alter table klavier.melde_schluessel enable row level security; alter table klavier.problem enable row level security;

create function klavier.melde_schluessel_neu() returns text language plpgsql set search_path = '' as $$
declare s text := 'melde_' || replace(gen_random_uuid()::text || gen_random_uuid()::text, '-', '');
begin insert into klavier.melde_schluessel (abdruck) values (sha256(convert_to(s, 'UTF8'))) on conflict (eins) do update set abdruck = excluded.abdruck; return s; end $$;
create function klavier.melde_pruefe(s text) returns void language plpgsql security definer set search_path = '' as $$
begin if not exists (select 1 from klavier.melde_schluessel where abdruck = sha256(convert_to(coalesce(s, ''), 'UTF8'))) then raise exception 'melde_schluessel'; end if; end $$;
-- Läuft bei jedem Aufruf mit. Kommt lange keiner, räumt klavier.nachts() aus 0009 täglich auf
create function klavier.probleme_raeumen() returns void language sql security definer set search_path = '' as $$
  update klavier.problem set bild = null where bild is not null and wann < now() - interval '30 days';
  update klavier.problem set netz = null where netz is not null and tag < current_date;
  delete from klavier.problem where wann < now() - interval '180 days' or nr is null and wann < now() - interval '2 days';
$$;

-- -> { id, nr: schon fertig gemeldet, aehnlich: Nummer eines fast gleichen Issues, titel: darf der Titel so bleiben, nochmal }
create function public.problem_annehmen(p_schluessel text, p_kennung text, p_worte text[], p_seite text, p_titel text, p_netz text, p_bild text default null) returns jsonb language plpgsql security definer set search_path = '' as $$
declare p klavier.problem; w integer[]; n bytea; b bytea; a integer; da boolean;
begin
  perform klavier.melde_pruefe(p_schluessel); perform klavier.probleme_raeumen();
  if p_kennung !~ '^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$' or length(p_seite) > 40 or coalesce(cardinality(p_worte), 0) > 400 or length(p_bild) > 1000100 then raise exception 'unlesbar'; end if;
  perform pg_advisory_xact_lock(715001); -- einer nach dem anderen, sonst rutschen gleichzeitige unter den Grenzen durch
  select array_agg(distinct hashtext(x) order by hashtext(x)) into w from unnest(p_worte) x; w := coalesce(w, '{}');
  select * into p from klavier.problem where kennung = p_kennung::uuid; da := found;
  if da and p.nr is not null then return jsonb_build_object('id', p.id, 'nr', p.nr); end if;
  if not da then
    n := klavier.netz_aus(btrim(split_part(coalesce(p_netz, ''), ',', 1)));
    if (select count(*) from klavier.problem where tag = current_date and netz = n) >= 8 or (select count(*) from klavier.problem where tag = current_date) >= 60 then raise exception 'zu_viele'; end if;
    if p_bild is not null then begin b := decode(p_bild, 'base64'); exception when others then raise exception 'unlesbar'; end; if octet_length(b) > 750000 then raise exception 'zu_gross'; end if; if substr(b, 1, 3) <> '\xffd8ff'::bytea then raise exception 'unlesbar'; end if; end if;
    insert into klavier.problem (kennung, netz, worte, seite, bild) values (p_kennung::uuid, n, w, p_seite, b) returning * into p;
  end if;
  -- Fast dieselben Worte: gleiche geteilt durch alle zusammen, ab drei Vierteln. Ganz kurze Texte nur, wenn sie genau gleich sind und von derselben Seite kommen
  select o.nr into a from klavier.problem o cross join lateral (select count(*) g from (select unnest(o.worte) intersect select unnest(p.worte)) i) x
    where o.nr is not null and o.id <> p.id and o.wann > now() - interval '90 days' and cardinality(p.worte) > 0
      and (o.worte = p.worte and o.seite = p.seite or least(cardinality(o.worte), cardinality(p.worte)) >= 4 and x.g >= .75 * (cardinality(o.worte) + cardinality(p.worte) - x.g))
    order by x.g desc, o.wann desc limit 1;
  return jsonb_build_object('id', p.id, 'nr', null, 'aehnlich', a, 'titel', klavier.sauber(coalesce(p_titel, '')), 'nochmal', da);
end $$;

-- Das Issue steht. -> wie oft es jetzt gemeldet ist
create function public.problem_fertig(p_schluessel text, p_id text, p_nr integer) returns integer language plpgsql security definer set search_path = '' as $$
declare m integer;
begin perform klavier.melde_pruefe(p_schluessel); update klavier.problem set nr = p_nr where id = p_id and nr is null; select count(*) into m from klavier.problem where nr = p_nr; update klavier.problem set mal = m where nr = p_nr; return m; end $$;

create function public.problem_liste() returns jsonb language plpgsql security definer set search_path = '' as $$
begin if not klavier.ist_admin() then raise exception 'nur_admin'; end if; perform klavier.probleme_raeumen();
  return coalesce((select jsonb_agg(jsonb_build_object('id', id, 'nr', nr, 'wann', wann, 'seite', seite, 'mal', mal)) from (select * from klavier.problem where bild is not null and nr is not null order by wann desc limit 30) x), '[]'); end $$;
create function public.problem_bild(p_id text) returns jsonb language plpgsql security definer set search_path = '' as $$
declare r jsonb;
begin if not klavier.ist_admin() then raise exception 'nur_admin'; end if;
  select jsonb_build_object('nr', nr, 'wann', wann, 'bild', translate(encode(bild, 'base64'), E'\n', '')) into r from klavier.problem where id = p_id and bild is not null and wann > now() - interval '30 days'; if r is null then raise exception 'nicht_da'; end if; return r; end $$;
create function public.problem_bild_weg(p_id text) returns void language plpgsql security definer set search_path = '' as $$
begin if not klavier.ist_admin() then raise exception 'nur_admin'; end if; update klavier.problem set bild = null where id = p_id; end $$;

revoke all on function klavier.melde_schluessel_neu(), klavier.melde_pruefe(text), klavier.probleme_raeumen(), klavier.netz_aus(text), public.problem_annehmen(text, text, text[], text, text, text, text), public.problem_fertig(text, text, integer), public.problem_liste(), public.problem_bild(text), public.problem_bild_weg(text) from public, anon, authenticated;
grant execute on function public.problem_annehmen(text, text, text[], text, text, text, text), public.problem_fertig(text, text, integer) to anon; -- ohne den Schlüssel der Vercel-Funktion geht beides nicht
grant execute on function public.problem_liste(), public.problem_bild(text), public.problem_bild_weg(text) to authenticated;

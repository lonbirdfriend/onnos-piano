-- Wahlweise, nach den Migrationen: Google und Apple schicken beim Anmelden Name und Bild mit. Das Programm braucht beides nicht, hier wird es vor dem Speichern verworfen.
-- Greift in die Tabellen von Supabase Auth ein. Darum einzeln: Klappt danach das Anmelden nicht, die beiden Zeilen ganz unten ausführen.
create or replace function klavier.namen_weg() returns trigger language plpgsql security definer set search_path = '' as $$
begin new.raw_user_meta_data := coalesce(new.raw_user_meta_data, '{}') - array['name', 'full_name', 'given_name', 'family_name', 'avatar_url', 'picture', 'preferred_username', 'user_name']; return new; end $$;
revoke all on function klavier.namen_weg() from public;
drop trigger if exists klavier_namen_weg on auth.users;
create trigger klavier_namen_weg before insert or update of raw_user_meta_data on auth.users for each row execute function klavier.namen_weg();
-- Zurücknehmen:
-- drop trigger klavier_namen_weg on auth.users;
-- drop function klavier.namen_weg();

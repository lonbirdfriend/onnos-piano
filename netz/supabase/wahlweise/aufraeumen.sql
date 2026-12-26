-- Wahlweise: jede Nacht aufräumen, auch wenn niemand etwas meldet. Dafür in Supabase unter Database > Extensions zuerst „pg_cron“ einschalten.
-- UNGEPRÜFT auf Supabase
select cron.schedule('klavier-aufraeumen', '17 3 * * *', $$ select klavier.probleme_raeumen() $$);

-- ============================================================
-- 04_grants.sql — виправлення "42501: permission denied for table ..."
--
-- Виконати в pgAdmin під ВЛАСНИКОМ таблиць (зазвичай postgres),
-- підключившись саме до бази AirMesure_clone (права видаються для кожної бази окремо).
-- ============================================================

-- 0. Діагностика: хто власник таблиць і які права є в admin_user
SELECT tablename, tableowner FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename;

SELECT table_name, string_agg(privilege_type, ', ' ORDER BY privilege_type) AS privileges
FROM information_schema.role_table_grants
WHERE grantee = 'admin_user' AND table_schema = 'public'
GROUP BY table_name
ORDER BY table_name;

-- 1. Повні права адміністратора на всі існуючі таблиці та послідовності
GRANT USAGE ON SCHEMA public TO admin_user;
GRANT ALL PRIVILEGES ON ALL TABLES    IN SCHEMA public TO admin_user;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO admin_user;

-- 2. Те саме для таблиць, які буде створено пізніше (діє для об'єктів, створених поточним користувачем)
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL ON TABLES    TO admin_user;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT ALL ON SEQUENCES TO admin_user;

-- 3. Користувач лише для читання (на випадок, якщо права теж не видано)
GRANT USAGE  ON SCHEMA public TO read_only_user;
GRANT SELECT ON ALL TABLES IN SCHEMA public TO read_only_user;
ALTER DEFAULT PRIVILEGES IN SCHEMA public GRANT SELECT ON TABLES TO read_only_user;

-- 4. Перевірка: має бути true для INSERT / SELECT
SELECT has_table_privilege('admin_user', 'public.station', 'INSERT') AS admin_can_insert,
       has_table_privilege('admin_user', 'public.station', 'SELECT') AS admin_can_select,
       has_table_privilege('read_only_user', 'public.station', 'INSERT') AS readonly_can_insert; -- має бути false

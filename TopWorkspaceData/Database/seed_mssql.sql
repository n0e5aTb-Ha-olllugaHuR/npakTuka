-- Тестовые данные TOP Workspace (MS SQL Server / T-SQL)
INSERT INTO roles (code, name, description) VALUES
(N'admin',   N'Администратор', N'Полный доступ, управление учетными записями и блокировка'),
(N'manager', N'Руководитель',  N'Управление проектами, командами и спринтами'),
(N'user',    N'Пользователь',  N'Стандартная работа с задачами, досками и чатами');

INSERT INTO users (login, password_hash, full_name, display_name, email, phone, position, department, status) VALUES
(N'admin',      N'$2b$12$demoHashAdmin0000000000000000000000000000000000000001', N'Администратор Системы',    N'Админ',       N'admin@topws.local',     N'+7-900-000-00-01', N'Системный администратор', N'ИТ',         N'active'),
(N'lead_alpha', N'$2b$12$demoHashLead00000000000000000000000000000000000000002', N'Иванов Алексей Петрович',  N'А. Иванов',   N'a.ivanov@topws.local',  N'+7-900-000-00-02', N'Тимлид',                  N'Разработка', N'active'),
(N'dev_one',    N'$2b$12$demoHashDev10000000000000000000000000000000000000003', N'Петров Дмитрий Сергеевич', N'Д. Петров',   N'd.petrov@topws.local',  N'+7-900-000-00-03', N'C# разработчик',          N'Разработка', N'active'),
(N'dev_two',    N'$2b$12$demoHashDev20000000000000000000000000000000000000004', N'Сидорова Мария Игоревна',  N'М. Сидорова', N'm.sidorova@topws.local',N'+7-900-000-00-04', N'WPF / UI разработчик',    N'Разработка', N'active'),
(N'qa_user',    N'$2b$12$demoHashQa00000000000000000000000000000000000000005', N'Козлов Никита Андреевич',  N'Н. Козлов',   N'n.kozlov@topws.local',  N'+7-900-000-00-05', N'Тестировщик',             N'QA',         N'active'),
(N'blocked_u',  N'$2b$12$demoHashBlk00000000000000000000000000000000000000006', N'Временная Учетка',         N'Блок-тест',   N'blocked@topws.local',   NULL,                N'Стажер',                  N'ИТ',         N'blocked');

INSERT INTO user_roles (user_id, role_id) VALUES (1,1),(1,2),(2,2),(2,3),(3,3),(4,3),(5,3),(6,3);
INSERT INTO teams (name, description, leader_id) VALUES (N'Core Platform', N'Команда разработки ядра', 2), (N'QA Team', N'Команда тестирования', 5);
INSERT INTO team_members (team_id, user_id, team_role) VALUES (1,2,N'lead'),(1,3,N'developer'),(1,4,N'developer'),(2,5,N'qa_lead'),(2,2,N'reviewer');
INSERT INTO projects (name, description, owner_team_id, created_by, status) VALUES (N'TOP Workspace MVP', N'Корпоративное WPF-приложение', 1, 2, N'active');
INSERT INTO project_teams (project_id, team_id, access_role) VALUES (1,1,N'owner'),(1,2,N'contributor');

INSERT INTO chats (chat_type, title, team_id, created_by) VALUES (N'direct', NULL, NULL, 2), (N'team', N'Core Platform', 1, 2), (N'corporate', N'Общий чат', NULL, 1);
INSERT INTO chat_members (chat_id, user_id, is_admin) VALUES (1,2,1),(1,3,0),(2,2,1),(2,3,0),(2,4,0),(3,1,1),(3,2,0),(3,3,0),(3,4,0),(3,5,0);
INSERT INTO messages (chat_id, author_id, body) VALUES (1,2,N'Проверь связи M:N.'), (1,3,N'Все связи и ограничения работают.'), (2,2,N'Синк в 14:00.');
INSERT INTO message_read_status (message_id, user_id, is_read, read_at) VALUES (1,3,1,'2026-12-18T10:05:00'),(2,2,1,'2026-12-18T10:07:00'),(3,3,1,'2026-12-18T10:15:00'),(3,4,0,NULL);

INSERT INTO task_statuses (code, name, sort_order, is_done) VALUES
(N'todo', N'К выполнению', 1, 0), (N'in_progress', N'В работе', 2, 0), (N'review', N'На проверке', 3, 0), (N'done', N'Готово', 4, 1), (N'cancelled', N'Отменено', 5, 1);

INSERT INTO boards (project_id, name, board_type) VALUES (1, N'Основная Kanban-доска', N'kanban'), (1, N'Scrum-доска Спринт 2', N'scrum');
INSERT INTO board_columns (board_id, status_id, name, sort_order, wip_limit) VALUES (1,1,N'Новые',1,NULL),(1,2,N'В работе',2,5),(1,3,N'Ревью',3,3),(1,4,N'Готово',4,NULL);

INSERT INTO tasks (project_id, board_column_id, status_id, title, description, reporter_id, primary_assignee_id, priority, due_date) VALUES
(1,4,4,N'Модуль авторизации', N'Пользователи, роли и хеш паролей', 2, 3, N'high', '2026-12-17'),
(1,2,2,N'Kanban-перемещение', N'Перетаскивание карточек с сохранением статуса', 2, 4, N'high', '2026-12-22'),
(1,1,1,N'Отчет Burndown Chart', N'График сгорания Story Points', 2, 3, N'medium', '2026-12-22');

INSERT INTO task_participants (task_id, user_id, participant_role, contribution_pct) VALUES
(1,3,N'primary',70.00),(1,4,N'co_executor',30.00),(1,5,N'watcher',NULL),
(2,4,N'primary',60.00),(2,3,N'co_executor',40.00),(2,2,N'watcher',NULL),
(3,3,N'primary',100.00),(3,5,N'watcher',NULL);

INSERT INTO tags (name, color_hex) VALUES (N'Backend',N'#1D4ED8'),(N'UI/WPF',N'#7C3AED'),(N'Database',N'#0F766E'),(N'Scrum',N'#B45309');
INSERT INTO task_tags (task_id, tag_id) VALUES (1,1),(1,3),(2,2),(2,1),(3,1),(3,4);

INSERT INTO scrum_projects (project_id, sprint_length_days, methodology_note) VALUES (1, 7, N'Учебный недельный спринт');
INSERT INTO product_backlog_items (scrum_project_id, title, user_story, priority, story_points, acceptance_criteria, status_id, rank_order) VALUES
(1, N'Авторизация и роли', N'Вход под учетной записью.', N'high', 5, N'Блокировка отключенных УЗ', 4, 1),
(1, N'Перемещение на Kanban', N'Перенос карточек.', N'high', 8, N'Статус сохраняется в БД', 2, 2),
(1, N'Burndown Chart', N'Остаток Story Points.', N'medium', 5, N'Плановые и оставшиеся SP', 1, 3);

INSERT INTO backlog_item_tasks (backlog_item_id, task_id) VALUES (1,1),(2,2),(3,3),(2,1);
INSERT INTO sprints (scrum_project_id, name, goal, start_date, end_date, state) VALUES
(1, N'Спринт 1', N'Ядро и схема БД', '2026-12-10', '2026-12-16', N'completed'),
(1, N'Спринт 2', N'Основной MVP',    '2026-12-17', '2026-12-23', N'active');
INSERT INTO sprint_backlog_items (sprint_id, backlog_item_id, status_id, is_active_assignment) VALUES (1,1,4,1),(2,2,2,1),(2,3,1,1);
INSERT INTO sprint_burndown_log (sprint_id, log_date, planned_sp, completed_sp, remaining_sp) VALUES (1,'2026-12-10',5,0,5),(1,'2026-12-16',5,5,0),(2,'2026-12-18',13,0,13);
INSERT INTO sprint_snapshots (sprint_id, planned_sp, completed_sp, incomplete_items_count, velocity_note) VALUES (1,5,5,0,N'Завершен в срок');
GO

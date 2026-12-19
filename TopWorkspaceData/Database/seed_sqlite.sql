PRAGMA foreign_keys = ON;

-- Роли (Echo)
INSERT INTO roles (code, name, description) VALUES
('admin',   'Администратор', 'Полный доступ, управление учетными записями и блокировка'),
('manager', 'Руководитель',  'Управление проектами, командами и спринтами'),
('user',    'Пользователь',  'Стандартная работа с задачами, досками и чатами');

-- Пользователи (пароли хранятся только как хеш)
INSERT INTO users (login, password_hash, full_name, display_name, email, phone, position, department, status) VALUES
('admin',      '$2b$12$demoHashAdmin0000000000000000000000000000000000000001', 'Администратор Системы',   'Админ',       'admin@topws.local',    '+7-900-000-00-01', 'Системный администратор', 'ИТ',         'active'),
('lead_alpha', '$2b$12$demoHashLead00000000000000000000000000000000000000002', 'Иванов Алексей Петрович', 'А. Иванов',   'a.ivanov@topws.local', '+7-900-000-00-02', 'Тимлид',                  'Разработка', 'active'),
('dev_one',    '$2b$12$demoHashDev10000000000000000000000000000000000000003', 'Петров Дмитрий Сергеевич','Д. Петров',   'd.petrov@topws.local', '+7-900-000-00-03', 'C# разработчик',          'Разработка', 'active'),
('dev_two',    '$2b$12$demoHashDev20000000000000000000000000000000000000004', 'Сидорова Мария Игоревна', 'М. Сидорова', 'm.sidorova@topws.local','+7-900-000-00-04','WPF / UI разработчик',    'Разработка', 'active'),
('qa_user',    '$2b$12$demoHashQa00000000000000000000000000000000000000005', 'Козлов Никита Андреевич', 'Н. Козлов',   'n.kozlov@topws.local', '+7-900-000-00-05', 'Тестировщик',             'QA',         'active'),
('blocked_u',  '$2b$12$demoHashBlk00000000000000000000000000000000000000006', 'Временная Учетка',        'Блок-тест',   'blocked@topws.local',  NULL,               'Стажер',                  'ИТ',         'blocked');

-- M:N user_roles (один пользователь может иметь несколько ролей)
INSERT INTO user_roles (user_id, role_id) VALUES
(1, 1), (1, 2),
(2, 2), (2, 3),
(3, 3),
(4, 3),
(5, 3),
(6, 3);

-- Команды
INSERT INTO teams (name, description, leader_id) VALUES
('Core Platform', 'Команда разработки ядра TOP Workspace', 2),
('QA Team',       'Команда тестирования и приемки',        5);

-- M:N team_members (один пользователь может состоять в нескольких командах)
INSERT INTO team_members (team_id, user_id, team_role) VALUES
(1, 2, 'lead'),
(1, 3, 'developer'),
(1, 4, 'developer'),
(2, 5, 'qa_lead'),
(2, 2, 'reviewer');

-- Проекты
INSERT INTO projects (name, description, owner_team_id, created_by, status) VALUES
('TOP Workspace MVP', 'Единое корпоративное WPF-приложение', 1, 2, 'active');

-- M:N project_teams (несколько команд участвуют в проекте)
INSERT INTO project_teams (project_id, team_id, access_role) VALUES
(1, 1, 'owner'),
(1, 2, 'contributor');

-- Чаты (India)
INSERT INTO chats (chat_type, title, team_id, created_by) VALUES
('direct',    NULL,                      NULL, 2),
('team',      'Команда Core Platform',   1,    2),
('corporate', 'Общий корпоративный чат', NULL, 1);

-- M:N chat_members
INSERT INTO chat_members (chat_id, user_id, is_admin) VALUES
(1, 2, 1), (1, 3, 0),
(2, 2, 1), (2, 3, 0), (2, 4, 0),
(3, 1, 1), (3, 2, 0), (3, 3, 0), (3, 4, 0), (3, 5, 0);

INSERT INTO messages (chat_id, author_id, body) VALUES
(1, 2, 'Привет! Проверь, пожалуйста, связи M:N в task_participants и backlog_item_tasks.'),
(1, 3, 'Привет! Все проверил, ограничения и сумма 100% проходят.'),
(2, 2, 'Коллеги, синк по доскам и спринтам в 14:00.'),
(3, 1, 'Добро пожаловать в корпоративный чат TOP Workspace!');

-- M:N message_read_status
INSERT INTO message_read_status (message_id, user_id, is_read, read_at) VALUES
(1, 3, 1, '2026-12-18 10:05:00'),
(2, 2, 1, '2026-12-18 10:07:00'),
(3, 3, 1, '2026-12-18 10:15:00'),
(3, 4, 0, NULL),
(4, 2, 1, '2026-12-18 09:00:00');

-- Статусы задач (Alfa / Foxtrot / Delta / Hotel)
INSERT INTO task_statuses (code, name, sort_order, is_done) VALUES
('todo',        'К выполнению', 1, 0),
('in_progress', 'В работе',     2, 0),
('review',      'На проверке',  3, 0),
('done',        'Готово',       4, 1),
('cancelled',   'Отменено',     5, 1);

-- Доски и колонки (Alfa)
INSERT INTO boards (project_id, name, board_type) VALUES
(1, 'Основная Kanban-доска', 'kanban'),
(1, 'Scrum-доска Спринт 2',  'scrum');

INSERT INTO board_columns (board_id, status_id, name, sort_order, wip_limit) VALUES
(1, 1, 'Новые',       1, NULL),
(1, 2, 'В работе',    2, 5),
(1, 3, 'Ревью',       3, 3),
(1, 4, 'Готово',      4, NULL),
(2, 1, 'To Do',       1, NULL),
(2, 2, 'In Progress', 2, 4),
(2, 3, 'Testing',     3, 3),
(2, 4, 'Done',        4, NULL);

-- Задачи (Foxtrot)
INSERT INTO tasks (project_id, board_column_id, status_id, title, description, reporter_id, primary_assignee_id, priority, due_date) VALUES
(1, 4, 4, 'Спроектировать модуль авторизации', 'Таблицы users, roles, user_roles и хеширование паролей', 2, 3, 'high',   '2026-12-17'),
(1, 2, 2, 'Реализовать Kanban-перемещение',   'Перетаскивание карточек с сохранением статуса на сервере', 2, 4, 'high',   '2026-12-22'),
(1, 1, 1, 'Настроить отчет Burndown Chart',   'График сгорания Story Points по дням спринта',             2, 3, 'medium', '2026-12-22');

-- M:N task_participants (сумма долей primary + co_executor = 100%)
INSERT INTO task_participants (task_id, user_id, participant_role, contribution_pct) VALUES
(1, 3, 'primary',     70.00),
(1, 4, 'co_executor', 30.00),
(1, 5, 'watcher',     NULL),
(2, 4, 'primary',     60.00),
(2, 3, 'co_executor', 40.00),
(2, 2, 'watcher',     NULL),
(3, 3, 'primary',    100.00),
(3, 5, 'watcher',     NULL);

-- Теги и M:N task_tags
INSERT INTO tags (name, color_hex) VALUES
('Backend',  '#1D4ED8'),
('UI/WPF',   '#7C3AED'),
('Database', '#0F766E'),
('Scrum',    '#B45309');

INSERT INTO task_tags (task_id, tag_id) VALUES
(1, 1), (1, 3),
(2, 2), (2, 1),
(3, 1), (3, 4);

INSERT INTO task_comments (task_id, author_id, body) VALUES
(1, 3, 'SQL-скрипты и тестовые роли загружены.'),
(2, 4, 'Подключила смену board_column_id и запись в task_history.');

INSERT INTO task_history (task_id, changed_by, field_name, old_value, new_value) VALUES
(1, 3, 'status_id',       '2', '4'),
(2, 4, 'board_column_id', '1', '2');

-- Scrum-проект и Product Backlog (Delta)
INSERT INTO scrum_projects (project_id, sprint_length_days, methodology_note) VALUES
(1, 7, 'Демонстрационный недельный спринт учебной практики');

INSERT INTO product_backlog_items (scrum_project_id, title, user_story, priority, story_points, acceptance_criteria, status_id, rank_order) VALUES
(1, 'Авторизация и роли пользователей', 'Как пользователь, я хочу входить под своей учетной записью.', 'high',   5, 'Вход по логину/паролю, блокировка отключенных УЗ', 4, 1),
(1, 'Перемещение задач на Kanban',      'Как участник, я хочу переносить карточки между колонками.',     'high',   8, 'Статус и колонка сохраняются в БД',                2, 2),
(1, 'Burndown Chart для спринта',       'Как руководитель, я хочу видеть остаток Story Points.',         'medium', 5, 'Расчет плановых, выполненных и оставшихся SP',     1, 3);

-- M:N backlog_item_tasks (декомпозиция историй на задачи и общие технические задачи)
INSERT INTO backlog_item_tasks (backlog_item_id, task_id) VALUES
(1, 1),
(2, 2),
(3, 3),
(2, 1);

-- Спринты
INSERT INTO sprints (scrum_project_id, name, goal, start_date, end_date, state) VALUES
(1, 'Спринт 1 — Ядро и схема БД', 'Согласовать схему БД и базовую авторизацию', '2026-12-10', '2026-12-16', 'completed'),
(1, 'Спринт 2 — Основной MVP',    'Реализовать Kanban-доску и Scrum-отчетность', '2026-12-17', '2026-12-23', 'active');

-- M:N sprint_backlog_items
INSERT INTO sprint_backlog_items (sprint_id, backlog_item_id, status_id, is_active_assignment, carried_over_from_sprint_id) VALUES
(1, 1, 4, 1, NULL),
(2, 2, 2, 1, NULL),
(2, 3, 1, 1, NULL);

-- Burndown и снимок (Hotel)
INSERT INTO sprint_burndown_log (sprint_id, log_date, planned_sp, completed_sp, remaining_sp) VALUES
(1, '2026-12-10', 5, 0, 5),
(1, '2026-12-13', 5, 2, 3),
(1, '2026-12-16', 5, 5, 0),
(2, '2026-12-18', 13, 0, 13);

INSERT INTO sprint_snapshots (sprint_id, planned_sp, completed_sp, incomplete_items_count, velocity_note) VALUES
(1, 5, 5, 0, 'Спринт 1 завершен полностью в срок.');

INSERT INTO sprint_item_status_history (sprint_backlog_item_id, old_status_id, new_status_id, changed_by, comment) VALUES
(1, 1, 2, 3, 'Взято в работу'),
(1, 2, 4, 5, 'Протестировано, принято'),
(2, 1, 2, 4, 'Начата разработка WPF-доски');

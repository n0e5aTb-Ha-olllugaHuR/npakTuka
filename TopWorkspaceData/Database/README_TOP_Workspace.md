# TOP Workspace — структура базы данных (28 таблиц, 9 связей M:N)

## Состав архива
- `schema_sqlite.sql` — полная схема SQLite (таблицы, индексы, триггеры, представления).
- `seed_sqlite.sql` — тестовые данные с заполненными M:N таблицами.
- `top_workspace.db` — готовая собранная база SQLite.
- `schema_mssql.sql` — полная схема MS SQL Server (T-SQL).
- `seed_mssql.sql` — тестовые данные для MS SQL Server (T-SQL).
- `er_top_workspace.png` — цветная ER-диаграмма с выделенными связующими таблицами M:N.
- `er_top_workspace.mmd` — исходник ER-диаграммы в формате Mermaid.

## Все связи многие-ко-многим (M:N)
1. `user_roles` (`users` ↔ `roles`) — у пользователя может быть несколько ролей.
2. `team_members` (`teams` ↔ `users`) — сотрудник может состоять в нескольких командах.
3. `project_teams` (`projects` ↔ `teams`) — над одним проектом могут работать несколько команд (`owner`, `contributor`, `observer`).
4. `chat_members` (`chats` ↔ `users`) — состав участников личных, командных и корпоративных чатов.
5. `message_read_status` (`messages` ↔ `users`) — отметка прочтения каждого сообщения каждым получателем.
6. `task_participants` (`tasks` ↔ `users`) — основной исполнитель (не более одного через `ux_task_single_primary`), соисполнители и наблюдатели с проверкой суммы вклада 100% (`v_task_contribution_check`).
7. `task_tags` (`tasks` ↔ `tags`) — теги для поиска и фильтрации задач.
8. `backlog_item_tasks` (`product_backlog_items` ↔ `tasks`) — декомпозиция элемента бэклога на несколько задач и связь общей задачи с несколькими историями.
9. `sprint_backlog_items` (`sprints` ↔ `product_backlog_items`) — история попадания/переноса элементов бэклога между спринтами (с триггером защиты от одновременного нахождения в двух активных спринтах).

## Представления (Views)
- `v_task_contribution_check` — проверяет, что сумма `contribution_pct` для `primary + co_executor` равна `100.00%`.
- `v_sprint_summary` — считает плановые, выполненные и оставшиеся Story Points по каждому спринту.

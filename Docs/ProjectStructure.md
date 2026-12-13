# Где искать код

| Путь от корня | Назначение |
| --- | --- |
| Assets/Scenes/Menu.unity | Готовая сцена меню |
| Assets/Scenes/Game.unity | Camera, Board, Tools, GameSystems, Environment, Canvas и EventSystem |
| Assets/Scripts/SessionData.cs, SessionDataCheck.cs | Вход и жизненный цикл сессии |
| Assets/Scripts/FlyCamera.cs | Камера, ограничения ввода |
| Assets/Scripts/Core/Model.cs | Данные и вычисляемые свойства |
| Assets/Scripts/Core/BoardCommands.cs, CharacterCommands.cs | Права, размещение, редактирование листов |
| Assets/Scripts/Core/Data.cs | Справочники навыков и предметов |
| Assets/Scripts/Core/Rolls.cs, Combat.cs, Initiative.cs | Правила, броски и очерёдность |
| Assets/Scripts/Board | BoardInput передаёт жест инструменту, BoardView применяет изменения, TokenSpawner создаёт экземпляры, TransformHandles управляет осями и кольцами. [Все компоненты](UnityComponentsGuide.md) |
| Assets/Scripts/Presentation | Каталог, анимации, геометрия кубиков |
| Assets/Scripts/UI | Desk, Windows, Library, Sheets, StatLine, Activity, ToolIcons, SettingsPanel |
| Assets/Scripts/Networking | Transport, Room, Changes и Diff |
| Assets/Scripts/Persistence | Campaigns, проверка и чтение файлов |
| Assets/Table | Папка Canvas с иконками и материалами, префабы, контроллеры, миниатюры |
| Assets/Resources | Исходные GLB, изображения карт, данные для объёма кубиков |
| Assets/Editor | Явный импорт новых моделей и сборка проверочного Player |
| Assets/Tests | Модульные проверки и сценарий для Windows |

## Персонаж или модель

Готовый персонаж создаётся через библиотеку. Выберите модель, имя и тип, затем перетащите лист на поле. Удаление с поля оставляет лист в библиотеке.

Для новой GLB положите файл с уникальным именем в Assets/Resources/Models/Characters. Проверьте импорт Mecanim, Idle, Walking_A и остальные имена из TableSetup. Добавьте соответствие предметов в Figure. Запустите SWADE → Добавить новые модели. Продублируйте карточку в обоих наборах моделей библиотеки и в ModelPicker, назначьте превью, ключ AssetTile и аргумент SetModel в Inspector. Проверьте габариты BoxCollider, ориентацию и миниатюру. Для декора используется папка Props. Изменяйте префабы в Prefab Mode. Импорт пропускает существующие файлы. Ручную привязку готовой модели можно добавить в Assets/Table/Catalog.asset.

## Добавление предмета

После изменения каталога продублируйте кнопку в Canvas → Windows → Inventory → Body → Give → Catalog → Viewport → Content. Измените подпись и строковый аргумент Sheets.Give в On Click(). В Data.Weapons используйте W с новым уникальным именем и выражением игрового урона. Имя является ключом, поэтому не переименовывайте старые записи без миграции. Проверьте SkillAttr, флаг twoHanded и совместимость со щитом в CharacterCommands. Для новой визуальной привязки добавьте имя узла в Figure.Gear и выбор в Dress. При отсутствии узла предмет остаётся только в данных. Проверьте надевание и снятие тестом.

# Unity 6000.6.3f1

1. Откройте рабочую папку SWADe-VTT через Unity Hub. Дождитесь импорта. Не меняйте версию редактора.
2. Для игры запустите Assets/Scenes/Menu.unity. Введите имя и порт, выберите создание комнаты. Второй участник указывает адрес ведущего и тот же порт. Локальный адрес для проверки на одном ПК — 127.0.0.1.
3. Для редактирования откройте Assets/Scenes/Game.unity. В Hierarchy видны Camera, Environment, Board, Tools, GameSystems, Canvas и EventSystem. В [руководстве](UnityComponentsGuide.md) описаны объекты, поля Inspector и события кнопок. Для локального теста можно запустить Game напрямую. По умолчанию запускается ведущий на порту 7777.
4. На Canvas находятся Desk, Sheets, Library, Activity, SettingsPanel, Canvas Scaler и Graphic Raycaster. Ссылки на кнопки, страницы и окна редактируются в Inspector. Раздел [Редактирование без Play](UserInterface.md) показывает, где искать элементы. Скрытые окна можно временно включать галочкой активности в Inspector.
5. В GameSystems → SessionDataCheck проверьте Camera, FlyCamera, Canvas с Desk и Assets/Table/Catalog.asset. В Board находятся Surface, Grid, Tokens, Maps, Decorations и Annotations. В Tools → Transform Handles дочерние Move и Rotate содержат по три Line Renderer. Их геометрия определяет изображение и зону захвата.
6. Команда SWADE → Добавить новые модели импортирует новые ключи из Characters и Props. Существующие записи каталога, префабы, контроллеры и миниатюры пропускаются. Для запуска игры эта команда не нужна.
7. Команда SWADE → Собрать проверочную версию создаёт Windows Development Build в Builds/Smoke. Сценарий запускается только по специальному аргументу командной строки. Обычный запуск открывает Menu.

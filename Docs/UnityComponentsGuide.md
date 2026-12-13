# Игровой стол в Unity Editor

Откройте **Assets/Scenes/Game.unity** в Unity 6000.6.3f1. Оставьте Play выключенным. Все объекты из таблиц уже сохранены в этой сцене. Для изменения существующего компонента выберите его объект в Hierarchy. Если восстанавливаете удалённый компонент, выберите Add Component, введите имя из таблицы и заполните поля, перетаскивая указанные объекты из Hierarchy или Project. Затем проверьте обратные ссылки на восстановленный компонент и сохраните сцену через Ctrl+S. При обычном открытии сцены запускать команды SWADE не требуется.

## С чего начать

| Что хотите изменить | Где открыть | Как проверить |
| --- | --- | --- |
| Начальный вид стола | Camera → Transform. Исходная позиция (8, 14, −12). Выберите нужный ракурс в Scene, выделите Camera и нажмите Ctrl+Shift+F | Запустите Game. После перемещения верните камеру в центр через настройки |
| Скорость приближения | Camera → Fly Camera → Zoom Speed. Для более медленной прокрутки попробуйте 0.01 вместо 0.02 | Прокрутите колесо над полем и внутри длинного списка |
| Вид ластика | Canvas → Toolbar → erase. Измените Image и текст, сохраните сцену | В Play нажмите L, начертите отрезок, нажмите E и пересеките отрезок |
| Точность попадания по штриху | Camera → Board Picker → Line Hit Pixels. Исходно 12 | В режиме V щёлкните около середины линии, затем нажмите Delete |
| Поворот декораций | Tools → Transform Handles → Angle Step. Исходно 15 градусов | Поставьте бочку. Нажмите T и вращайте кольцо с Ctrl |
| Размеры окна листа | Canvas → Windows → CharacterSheet. Включите объект в Inspector, нажмите F в Scene и выберите Rect Tool. В Body → Tabs находятся вкладки | Перед сохранением верните скрытым окнам прежнюю активность. Откройте лист двойным щелчком по связанному токену |

Изменения в Play обычно теряются после остановки. Для постоянной правки повторите выбранные значения в Edit Mode. Для элементов с Layout Group меняйте отступы группы либо Layout Element дочернего объекта.

## Связи при запуске

Путь файла компонента поля — **Assets/Scripts/Board/ИмяКомпонента.cs**. Исключения указаны отдельно. Если в таблице указан **Session**, перетащите GameSystems с SessionDataCheck. В **Interface Controller** нужен Canvas с Desk. В **Main Camera** нужна корневая Camera. Внутри Canvas есть свои кнопки с похожими именами.

1. В **GameSystems → Session Data Check** (Assets/Scripts/SessionDataCheck.cs) назначьте Main Camera, Model Catalog из Assets/Table/Catalog.asset, Interface Controller и Camera Controller с FlyCamera на Camera. Start открывает Room, Update обрабатывает входящие команды. При выходе из комнаты OnDestroy освобождает соединение.
2. На **Canvas → Desk** (Assets/Scripts/UI/Desk.cs) укажите Board View с Board и Board Input с Tools. Проверьте Root = Canvas, Names = Canvas/Nameplates, Window Layer = Canvas/Windows, Hud = Canvas Group и Raycaster = Graphic Raycaster этого Canvas. Для ввода нужен EventSystem с Input System UI Input Module.
3. На **Camera → Fly Camera** (Assets/Scripts/FlyCamera.cs) назначьте Interface Controller и Board Input с Tools. Move Speed 10, Vertical Speed 8, Rotate Speed 0.2, Smoothing 10. Min Height 1, Max Height 40, Bounds Half Size 30. Expand For Large Boards расширяет эти пределы для больших карт. Center восстанавливает стартовый ракурс, Frame наводится на точку, TopDown смотрит сверху. Для проверки используйте WASD, левый Shift, C, среднюю кнопку и колесо. При наборе текста и перетаскивании объекта камера должна стоять.
4. На **Camera → Board Picker** укажите Main Camera и Session. Ground переводит положение курсора в точку на высоте Y = 0. Pick ищет ближайший коллайдер, LineAt — отрезок в экранных координатах. Для карты нужен режим B. Не смещайте и не поворачивайте корневой Board, пока логика координат использует мировые оси X и Z.

## Поле и объекты

| Hierarchy → компонент | Ссылки и параметры | Что делает и как проверить |
| --- | --- | --- |
| Board → BoardView | Appearance = Surface, Grid = Grid, Spawner = Tokens, Selection = Tools/Selection, Picker и Main Camera = Camera. Dice = GameSystems с Dice3D. Dice Shader = Universal Render Pipeline/Lit | Apply принимает изменения Room. Переместите одну модель и убедитесь, что соседние экземпляры под Tokens сохранились |
| Board/Surface → BoardAppearance | Surface = Renderer этого Plane, Sunlight = Environment/Directional Light, Navigation = Camera. Edges по порядку North Edge, East Edge, South Edge, West Edge из Board. Plane Size 10 | Установите основной материал через Mesh Renderer. Цвета Moss и Slate используются при смене покрытия. Измените ширину стола, проверьте рамку, затем поменяйте освещение. Интенсивность в кампании умножается на исходную силу света |
| Board/Grid → GridController | Mesh Filter и Grid Renderer с этого объекта. Mesh = Assets/Table/Canvas/Grid.asset. Prefer Scene Mesh включён | При исходных 20×20 используется готовая сетка. При изменении размера Apply заполняет временный Mesh. Для собственной толщины, высоты или цвета снимите Prefer Scene Mesh. Начальные Line Width 0.032 и Line Height 0.055. Проверьте 20→22→20 и переключатель видимости |
| Board/Maps → TextureCache | Session | Get загружает изображение по ключу из папки кампании. Поставьте одну картинку дважды. При выходе из сцены кэш освобождается |
| Board/Tokens → TokenSpawner | Tokens, Maps, Decorations, Annotations из Board, Nameplates = Canvas/Nameplates, Catalog = Assets/Table/Catalog.asset, Textures = Board/Maps | Spawn размещает экземпляр в родителе нужного типа. Walk Speed 6, Run Speed 10, Label Height 1.68. В Play перетащите рыцаря и бочку, проверьте Tokens и Decorations |

В Token Spawner все ссылки на визуальные шаблоны берутся из **Assets/Table/Canvas**. Map Prefab = Map.prefab, Note Prefab = Note.prefab, Line Prefab = Stroke.prefab. Для Selection Prefab и Trail Prefab назначьте Line Renderer из Selection.prefab и Path.prefab. В Label Prefab нужен дочерний TMP Text из Nameplate.prefab. Настраивайте кольцо, путь и подпись в Prefab Mode. Их экземпляры создаются вместе с объектом игры.

PieceView.cs хранит состояние одного экземпляра, обновляет выделение, подпись, пройденный путь и вызывает Figure. MapView.cs задаёт пропорции карты, прозрачность и порядок через Mesh Renderer. Это обычные классы C#. Их нет в Add Component. Данные листа живут в Character, а связь хранится в Piece.sheet. Для модели без листа используйте вкладку «Модели».

## Ввод и инструменты

1. На Tools добавляется **BoardInput**. Ссылки Picker = Camera, Context = Canvas/Selection, Tools = Canvas/Toolbar, Interface Controller = Canvas. Перетащите Tools/Selection в каждое из трёх полей Selection, Movement, Rotation. Handles = Tools/Transform Handles. Остальные поля Ruler, Drawing, Eraser, Target ведут на одноимённых детей Tools. Порог переноса Drag Threshold Pixels равен 4, Double Click Seconds равен 0.32. Tick обрабатывает жест, CancelGesture отменяет предпросмотр.
2. На **Tools/Selection** размещены три компонента. В каждом укажите Session. В TokenMovement и TokenRotation поле Selection ссылается на TokenSelection того же объекта. В TokenMovement поле Board указывает на BoardView. В TokenRotation поле Step Degrees равно 45. При его изменении исправьте подпись +45° в Canvas/Selection. Выберите несколько фигур с Ctrl и нажмите Q. Потяните за фигуру, нажмите Esc, сразу щёлкните по исходной клетке. Кнопка удаления вызывает TokenSelection.DeleteSelectedTokens и оставляет лист в библиотеке.
3. В **Tools/Transform Handles → TransformHandles** укажите Main Camera и Interface Controller. Move Root = Move, Rotate Root = Rotate. В массивах Arrows и Rings должно быть по три Line Renderer из соответствующей группы в порядке X, Y, Z. Handle Pixels 105 задаёт видимый размер, Hit Pixels 11 — ширину захвата. Distance Step 0.5 и Angle Step 15 действуют с Ctrl. Выделите одну незаблокированную декорацию и нажмите G или T. Оси и кольца работают только у ведущего. Для проверки нажмите Esc посередине поворота, затем повторите и отпустите кнопку на поле.
4. В **Tools/Ruler → RulerTool** укажите Line Renderer этого объекта и Interface Controller. Оставьте две позиции в мировых координатах. Lift 0.09 поднимает линию над поверхностью. Measure показывает расстояние, Clear скрывает отрезок. Нажмите R и проведите по полю. Временная линия исчезает после отпускания.
5. На **Tools/Drawing → DrawingTool** задайте Session. На **Tools/Eraser → EraserTool** задайте Session и Picker = Camera. В Canvas/Drawing кнопки отмены и полной очистки вызывают UndoLastLine и ConfirmClearLines у DrawingTool. Проверьте L, E, Ctrl+Z и отмену диалога очистки. Заблокированные линии остаются.
6. На **Tools/Target → TargetSelection** нужен Interface Controller. ChooseAttackTarget в контекстном меню запускает Begin. Выберите токен с листом, нажмите «Атаковать», щёлкните по другому связанному токену. Resolve открывает подтверждение действия. До подтверждения можно выйти из выбора цели через Esc.
7. На **Canvas/Selection → ContextMenuController** назначьте Interface Controller, Selection = Tools/Selection и Board = Board. Token Gap 60 и Handles Gap 182 меняют отступ панели. Refresh определяет доступность действий, Follow следит за выделенным объектом. У кнопок листа, проверки, атаки, состояний, создания листа и свойств в On Click назначены OpenCharacterSheet, OpenCheck, ChooseAttackTarget, OpenStates, CreateCharacter и OpenProperties. Кнопку поворота связывайте с Tools/Selection → TokenRotation.RotateSelected.

## Кнопки Toolbar

На **Canvas/Toolbar → ToolController** задайте Interface Controller. В Bindings каждый элемент связывает режим Tool, Shortcut, Button, Host Only и текст Hint. Для проверки самого события выделите дочернюю кнопку, откройте Button → On Click (), перетащите туда объект Toolbar и выберите метод из таблицы. Если событие уже существует, замените назначение в этой строке. Дублирование слушателей приводит к двум вызовам.

| Кнопка | Tool | Клавиша | Метод ToolController | Host Only |
| --- | --- | --- | --- | --- |
| select | Select | V | SelectObjects | нет |
| move | Move | M | MoveObjects | нет |
| measure | Measure | R | MeasureDistance | нет |
| edit | Edit | B | EditMap | да |
| line | Line | L | DrawLine | да |
| note | Note | N | AddNote | да |
| erase | Erase | E | EraseLines | да |

Кнопка сворачивания вызывает Fold. При смене клавиши обновите и текст подсказки ToolIcons на кнопке. Поле Tools в Desk ещё используется в проверочной сборке для нажатия на существующие кнопки. При замене кнопки обновите там ту же ссылку. Проверка прав выполняется также в Core/BoardCommands.cs у ведущего.

### Новый инструмент

1. Добавьте значение в конец BoardTool в ToolController.cs. Существующие номера хранятся в сцене. Создайте открытый метод без аргументов, вызывающий Choose с новым значением.
2. Добавьте поведение на отдельный дочерний объект Tools. В BoardInput заведите сериализованную ссылку и передайте в компонент уже прочитанный жест. Обработайте отмену, потерю фокуса и отпускание поверх окна. Если действие меняет мир, добавьте команду и тест прав.
3. В Canvas/Toolbar продублируйте похожую кнопку, измените иконку, подсказку и On Click. Добавьте запись в Bindings. Привяжите новый инструмент на Tools. Проверьте мышь, клавишу, переключение на R во время жеста и подключение игрока.

## Окна и другие системы

В этой версии компоненты из Assets/Scripts/UI остаются на Canvas. В их ссылках типа Windows нужен компонент на Header соответствующего окна из Canvas/Windows. У заголовка проверьте Frame = само окно, Content = его Body, Close и Minimise = кнопки с Windows.Hide и Windows.Fold. Метод Show поднимает окно поверх остальных. Для нового окна продублируйте похожее окно в Edit Mode, переименуйте, проверьте внутренние ссылки и назначьте кнопке открытия Show на новом Header. Подключите собственный контроллер, если требуется обновление данных.

| Файл и место | Где менять и как проверять |
| --- | --- |
| UI/Desk.cs на Canvas | Session, Participants, Campaigns, Confirm и Note. Проверьте открытие сессии, выбор слота и диалог подтверждения. Over и Typing защищают ввод |
| UI/Library.cs на Canvas, UI/AssetTile.cs на карточках | Проверьте Asset Dock и Windows/AssetManager. Toggle раскрывает док, Expand открывает библиотеку. Для карточки назначьте Library и ключ из Catalog. Open и OnEndDrag размещают ресурс. Измените фильтр и перетащите модель |
| UI/Sheets.cs на Canvas, UI/StatLine.cs на строках | CharacterSheet, Inventory, TraitRoll, Action. В CharacterSheet/Body/Основное/Attributes/Agility измените оформление строки. Tab выбирает вкладку, CurrentBag открывает снаряжение. Измените Ловкость и проверьте бросок |
| UI/SettingsPanel.cs на Canvas | Окна Board, Camera, Display, Objects и Properties открываются через Field, CameraPanel, Display, Objects и выбор свойств. Проверьте изменение размера поля и скрытие подписей |
| UI/Activity.cs на Canvas | Dice, Journal, Initiative. OpenTray открывает кости, Journal открывает журнал, Order показывает порядок ходов. Сделайте бросок и найдите запись |
| Presentation/ModelCatalog.cs и Presentation/Figure.cs | Catalog.asset связывает ключ, префаб и миниатюру. В Assets/Table/Prefabs откройте Knight в Prefab Mode, проверьте коллайдер на корне и Animator на модели. Figure.Dress и Play управляют снаряжением и клипами из кода. Проверьте смену предмета и движение. Разделение Figure запланировано на этап 3 |
| Presentation/Dice3D.cs на GameSystems | BoardView вызывает Init и Roll. Результаты вычисляет Core/Rolls.cs. Выключите 3D-кубики в Display и проверьте, что запись приходит в Journal |
| Networking/Room.cs, Persistence/Campaigns.cs, Core | Обычные классы. Submit передаёт команду ведущему. Изменение возвращается через Changed. Write и Read работают с данными кампании. Проверяйте по [сценариям](Testing.md) |

## Перед сохранением

Проверьте Console, сохраните Game и запустите **Window → General → Test Runner → EditMode → Swade.Tests**. GameSceneTests проверяет ссылки компонентов поля и методы кнопок, включая неактивные окна. Если проверка указывает имя кнопки, найдите её в Canvas и посмотрите On Click. После изменения сцены пересоберите проверочный Player. Старая сборка содержит прежние ссылки.

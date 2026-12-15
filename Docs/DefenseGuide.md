# Защита учебного стола

## Что показать за три минуты

1. Откройте Game без Play. Разверните Canvas → Selection и выберите «Имя». В Inspector видно привязанное событие. Покажите GameSystems, Board/Tokens и префаб Knight из Assets/Table/Prefabs.
2. Запустите Menu, создайте комнату. Перетащите две модели из библиотеки, подпишите одну. Измените облик и запустите «Жест». Откройте Animator на вложенной модели. Перетащите её через несколько клеток и нажмите Esc для отмены. Повторите с отпусканием.
3. Щёлкните по фигуркам с Ctrl, выберите «Сессия → Инициатива → Добавить → Раздать карты». Откройте раунд, передайте ход. В «Участниках» ведущий может назначить выделенную фигурку игроку.
4. Бросьте две d6. Ведущий один раз определяет числа, журнал и 3D-представление читают один результат. Вручную собранный лоток демонстрируйте после проверки по [инструкции](FirstD6.md).
5. Сохраните стол, удалите фигурку и загрузите файл. Покажите восстановленные имя, позицию и очередь.

## Как читать список

Ссылки ведут прямо к файлам. У обычного класса C# нет собственного объекта в Hierarchy. Такие классы вызываются компонентами сцены. Подробные связи Inspector приведены в [справочнике компонентов](UnityComponentsGuide.md), настройка карточки и Animator в [UnitySetup](UnitySetup.md). Все пути ниже относятся к Game, кроме раздела Menu. Чтобы изменить поведение компонента, сначала проверьте его сериализованные поля в Inspector.

## Запуск, меню и камера


### [MenuController.cs](../Assets/Scripts/MenuController.cs)

Menu → MenuController. Через поля nameInput, ipInput, portInput и statusText связаны три TMP Input Field и сообщение об ошибке. OnHostClicked и OnJoinClicked передают роль в Begin. Он читает ввод, проверяет порт, записывает SessionData и загружает Game.

### [MenuCameraOrbit.cs](../Assets/Scripts/MenuCameraOrbit.cs)

Menu → CameraPivot. Update поворачивает Transform с учётом времени кадра. Скорость меняет Rotation Speed.

### [Flicker.cs](../Assets/Scripts/Flicker.cs)

Point Light в окружении меню. Start запоминает Light и исходную яркость. Update плавно меняет интенсивность шумом Perlin. Амплитуда задаётся множителем при шуме.

### [SessionData.cs](../Assets/Scripts/SessionData.cs)

Статические поля имени, адреса, порта и роли живут при смене сцены. Методов нет. При прямом Play из Game начальная роль ведущего.

### [SessionDataCheck.cs](../Assets/Scripts/SessionDataCheck.cs)

GameSystems. Start читает SessionData, открывает хранилище, создаёт Room, задаёт Cell Size, вызывает Start комнаты и Connect интерфейса. Update вызывает Pump и Tick. OnDestroy снимает подписки, закрывает сокеты и восстанавливает режим работы в фоне. Проверьте Camera, Catalog, Canvas и FlyCamera.

### [FlyCamera.cs](../Assets/Scripts/FlyCamera.cs)

Camera. Awake запоминает старт, Center возвращает к нему, Frame фокусирует выбранную точку, TopDown ставит камеру сверху, Bounds получает размер доски. LateUpdate блокирует управление при наборе текста и захвате мыши. Move нормализует WASD и меняет высоту. OrbitAndZoom читает среднюю кнопку и колесо. Скорости, границы и плавность меняются здесь.

## Ввод и инструменты


### [BoardInput.cs](../Assets/Scripts/Board/BoardInput.cs)

Tools. BoardPointer читает Mouse, Keyboard и попадание в UI один раз за кадр. Tick распределяет ввод между инструментами. HandleKeyboard проверяет клавиши. BeginGesture запоминает начало. SelectAtPointer обрабатывает выбор и Ctrl. UpdateGesture отличает щелчок от перетаскивания по Drag Threshold Pixels. CancelGesture отменяет жест. Drop переводит координаты экрана в поле, Place передаёт команду. Select меняет выбор, SelectedIds копирует его для раздачи. ResetTools возвращает выбор, Refresh обновляет панель.

### [BoardPicker.cs](../Assets/Scripts/Board/BoardPicker.cs)

Camera. Ground пересекает луч камеры с плоскостью стола. Pick выбирает объект по коллайдеру. ProjectLine переводит концы штриха в экранные координаты. LineAt с помощью DistanceToSegment ищет близкий штрих. За точность отвечает Line Hit Pixels.

### [TokenSelection.cs](../Assets/Scripts/Board/TokenSelection.cs)

Tools/Selection. Ссылка Session ведёт на GameSystems. Select заменяет выбор, Toggle добавляет или убирает ID, Contains проверяет наличие, Remove убирает один ID, Clear очищает. CanEdit и CanMoveAll проверяют права. DeleteSelectedTokens просит Room убрать выбранные объекты.

### [TokenMovement.cs](../Assets/Scripts/Board/TokenMovement.cs)

Tools/Selection. Preview вычисляет сдвиг от точки нажатия, использует Board.Bound и показывает результат через BoardView. Finish отправляет конечные координаты каждого объекта или возвращает модель при отмене. Ссылки Session, Selection, Board.

### [TokenRotation.cs](../Assets/Scripts/Board/TokenRotation.cs)

Tools/Selection. RotateSelected отправляет поворот каждой доступной фигурки на Step Degrees. При изменении шага обновите подпись кнопки.

### [ContextMenuController.cs](../Assets/Scripts/Board/ContextMenuController.cs)

Canvas/Selection. Refresh включает доступные кнопки, Follow переводит координаты объекта на экран. Отступы Token Gap и Handles Gap. RenameToken вызывает Desk, ToggleGear переключает аксессуар, PlayAttack просит показать анимацию, OpenProperties открывает настройки.

### [ToolController.cs](../Assets/Scripts/Board/ToolController.cs)

Canvas/Toolbar. SelectObjects, MoveObjects, MeasureDistance, EditMap, DrawLine, AddNote и EraseLines выбирают соответствующий режим через Choose. CheckShortcut проверяет клавиши из Bindings. Fold сворачивает инструменты, RefreshToolbar обновляет активность и подсветку кнопок.

### [DrawingTool.cs](../Assets/Scripts/Board/DrawingTool.cs)

Tools/Drawing. Draw записывает два конца ручной линии. UndoLastLine убирает последнюю незапертую линию. ConfirmClearLines запрашивает подтверждение, ClearLines отправляет команду очистки.

### [EraserTool.cs](../Assets/Scripts/Board/EraserTool.cs)

Найдите в Hierarchy по t:EraserTool под Tools. Erase следит за движением мыши, TouchesStroke проверяет касание штриха по экранным отрезкам, Cross определяет сторону относительно линии. Cancel заканчивает жест. Настройте Session и Picker.

### [RulerTool.cs](../Assets/Scripts/Board/RulerTool.cs)

Tools/Ruler. Measure выставляет две точки Line Renderer и делит длину на размер клетки. Clear скрывает линию. Lift задаёт отступ над полем. С движением фигурки линейка не связана.

### [TransformHandles.cs](../Assets/Scripts/Board/TransformHandles.cs)

Tools/Transform Handles. Process обрабатывает захват оси и подтверждение позы декорации или карты. Mode включает стрелки либо кольца. ScreenAt проецирует точку, Pick ищет ось, Angle определяет угол, RingRadius радиус. Cancel возвращает исходную позу. Поля Arrows, Rings, Hit Pixels, Angle Step и Distance Step задают вид и шаг.

## Поле, префабы и анимации


### [BoardAppearance.cs](../Assets/Scripts/Board/BoardAppearance.cs)

Board/Surface. Awake сохраняет исходные значения Renderer, Light и рамки. Apply обновляет размеры поверхности, цвет, свет и границы FlyCamera. ResizeFrame сдвигает края относительно исходного положения. OnDestroy освобождает экземпляр материала. Оттенки Moss и Slate задаёт Inspector.

### [GridController.cs](../Assets/Scripts/Board/GridController.cs)

Board/Grid. Awake запоминает Mesh Filter со штатным Grid.asset. Apply показывает или скрывает Mesh Renderer и масштабирует сетку. При другом числе строк или столбцов существующий механизм AddStrip заполняет временную разметку. OnDestroy освобождает её. Оставьте Prefer Scene Mesh включённым для стандартной доски. Толщина и цвет относятся к динамической разметке.

### [BoardView.cs](../Assets/Scripts/Board/BoardView.cs)

Board. Apply принимает изменения, Sync обновляет экземпляр или просит TokenSpawner создать его. Base, At, Angles и LineEnd переводят данные в позицию, высоту, углы и конец штриха. Pose и Preview показывают изменения до подтверждения. Panel переводит координаты в Canvas. Tick обновляет представления. Texture обращается к кэшу, ClearDice очищает показ, Pick и LineAt обращаются к BoardPicker.

### [TokenSpawner.cs](../Assets/Scripts/Board/TokenSpawner.cs)

Board/Tokens. Spawn берёт префаб из каталога или поля Inspector, вызывает Instantiate и привязывает подпись и кольцо к PieceView. UpdatePiece передаёт скорость ходьбы, выделение и высоту подписи. Место появления задают Tokens, Maps, Decorations, Annotations.

### [PieceView.cs](../Assets/Scripts/Board/PieceView.cs)

Обычный класс одного экземпляра. Конструктор запоминает Transform, TMP и Renderer, BindToken подключает Figure и кольцо. Apply читает Piece, UpdateStroke задаёт ручную линию. SetPose ставит точную позу, Preview показывает перетаскивание. Tick приближает модель к полученной позиции. Attack вызывает Figure, SetSelected меняет выделение, PositionLabel размещает имя, Remove удаляет модель и подпись.

### [MapView.cs](../Assets/Scripts/Board/MapView.cs)

Для одной карты конструктор запоминает визуальные компоненты, Apply задаёт изображение, пропорции, прозрачность и положение слоя. Материал задаётся на Map.prefab.

### [TextureCache.cs](../Assets/Scripts/Board/TextureCache.cs)

Board/Maps. Get по ключу запрашивает изображение у хранилища, повторно использует загруженную Texture2D. OnDestroy освобождает текстуры. Session указывает на GameSystems.

### [ModelCatalog.cs](../Assets/Scripts/Presentation/ModelCatalog.cs)

Assets/Table/Catalog.asset. Это ScriptableObject для общих ресурсов. Model содержит ключ, тип, название, Prefab и миниатюру. Find ищет элемент по типу и ключу. Добавляйте статические модели в список Models.

### [Figure.cs](../Assets/Scripts/Presentation/Figure.cs)

Обычный класс, создаётся в PieceView для вложенного Animator. GearNode ищет узел аксессуара. Конструктор запоминает Renderer и параметры Animator. Dress показывает или скрывает аксессуар. Attack запускает жест, Tick сообщает о движении. ChangeState включает уже существующее состояние исходного контроллера без параметров. Для собственных переходов задайте оба параметра по инструкции UnitySetup.

## Данные и команды


### [Model.cs](../Assets/Scripts/Core/Model.cs)

Обычные данные. Entity даёт ID, Player хранит участника, Piece положение и имя объекта. Board.Bound находит центр клетки и ограничивает координаты краями. World.Piece ищет объект, World.Log добавляет запись и оставляет последние 200. Entry хранит сообщение, Battle и Slot хранят порядок и карты, Current возвращает активную запись. Face и Effects передают разовые результаты. Конструктор Command заполняет запрос, InvalidMove передаёт причину отказа.

### [BoardCommands.cs](../Assets/Scripts/Core/BoardCommands.cs)

Класс Table. Конструктор получает World, проверку доступности ресурсов и Random. Apply разбирает команды. Require прерывает недопустимые запросы, CanEdit проверяет роль и владельца. Edit меняет объект, Place добавляет запись, Position ставит координаты, Properties отвечает за замок, копию и внешний вид, Settings меняет поле. Проверки делаются на ведущем даже при скрытых кнопках.

### [Initiative.cs](../Assets/Scripts/Core/Initiative.cs)

Rank даёт номинал, Suit знак масти, Red её цвет, Label полную подпись. Add добавляет выбранных участников. Deal проводит раунд, Draw вытягивает случайную карту без возвращения, Refill собирает колоду. Pending ищет следующего участника, Next завершает ход. Remove исключает фигурку из списка. [Ручное управление и Inspector](Initiative.md).

### [TableDice.cs](../Assets/Scripts/Core/TableDice.cs)

Supported проверяет тип, Space количество физических мест. Roll сначала проверяет весь выбор, затем получает числа и записывает грани и сумму. Tens и Ones делят d100 для двух моделей. Capacity ограничивает места, меняйте его только вместе с Places.

## Сеть и файлы


### [Room.cs](../Assets/Scripts/Networking/Room.cs)

Создаётся на GameSystems из SessionDataCheck. Конструктор получает Campaigns и функцию каталога. Asset проверяет наличие ресурса. Start слушает порт либо подключается. Join принимает имя и идентификатор. Load заменяет стол, Publish рассылает изменения. Submit выполняет команду ведущего либо передаёт её по сети. Pump читает очередь, FromClient проверяет запрос, FromServer принимает данные или карту. Dispose закрывает транспорт.

### [Changes.cs](../Assets/Scripts/Networking/Changes.cs)

Diff.Take сравнивает текущее состояние с предыдущим. Внутри Changed запоминает значение, Field сравнивает JSON. Changes.Apply обновляет клиентскую копию, Merge добавляет, заменяет и убирает записи по ID. Полный снимок нужен при подключении и загрузке. Остаток колоды и личные сообщения остаются у ведущего.

### [Transport.cs](../Assets/Scripts/Networking/Transport.cs)

TCP без компонентов Unity. Listen принимает соединения, Join инициирует соединение. Peer представляет одну сторону. Send ставит текст или байты в очередь, Write передаёт размер и содержимое, Read дочитывает точное число байтов, Run принимает сообщения. Pump передаёт события главному потоку. Dispose закрывает отдельное соединение либо весь транспорт. Для смены порта используйте меню.

### [Campaigns.cs](../Assets/Scripts/Persistence/Campaigns.cs)

Конструктор готовит папки. Hash считает контрольную сумму, IsKey проверяет ключ, Image даёт путь к карте. Import читает файл, Store проверяет и сохраняет его. List перечисляет столы, PathFor проверяет имя. Write записывает временный файл, Read сверяет контрольную сумму, версию и ссылки. Корневой каталог передаёт SessionDataCheck.

## Canvas и повторяемые строки


### [Desk.cs](../Assets/Scripts/UI/Desk.cs)

Canvas. Connect соединяет ссылки на GameSystems, комнату и интерфейс. Disconnect снимает подписки. Changed обновляет BoardView и открытые панели, Tick читает ввод и скрывает сообщения. Typing проверяет фокус TMP, Over проверяет Graphic Raycaster. ToggleHud переключает Canvas Group, HideWindows закрывает окна, CloseTop закрывает верхнее. Toast и Hint показывают сообщение или подсказку. Safe выводит ошибку, Confirm сохраняет действие, Proceed подтверждает его. ExitRoom возвращает в Menu. Details открывает свойства, Note и RenameToken используют одно окно, PlaceNote применяет введённое. Session и RefreshSession показывают данные комнаты, Rename меняет название стола. Battle открывает окно инициативы. People и RefreshPlayers показывают участников и назначение владельца. Saves выводит файлы, Load подтверждает загрузку, Save вызывает локальный Write после проверки имени. Ссылки на кнопки и окна находятся на этом компоненте.

### [Library.cs](../Assets/Scripts/UI/Library.cs)

Canvas. Shelf объединяет вкладки, поиск и страницы. Toggle открывает Dock, Expand полное окно, Hide закрывает. Select меняет категорию, Refresh заполняет страницу, локальный Add переиспользует готовые плитки, Filter ищет по названию. OpenTile размещает модель, находит фигурку или загружает стол. Drag ведёт изображение за курсором, Drop передаёт позицию BoardInput. Import отправляет файл карты в Campaigns. Назначения Compact, Full и Template видны в Inspector.

### [AssetTile.cs](../Assets/Scripts/UI/AssetTile.cs)

Карточки библиотеки и AssetTile.prefab. Open вызывает OpenTile. OnBeginDrag отменяет обычный клик, OnDrag перемещает подсказку, OnEndDrag вызывает Drop. Укажите Library, Button, Preview, Label, Kind и Key.

### [Activity.cs](../Assets/Scripts/UI/Activity.cs)

Canvas. OpenTray открывает кости, ThrowDie добавляет тип, RemoveDie убирает один, ClearDice очищает набор и лоток. SelectionText собирает подпись, DisplaySelection обновляет её, RollSelected отправляет типы ведущему. Journal открывает журнал, Filter заполняет строки выбранной категории, Send отправляет сообщение. Order открывает список, AddSelected передаёт ID выбранных фигурок ведущему, Turn передаёт команду, Fold сворачивает полосу. CardText форматирует масть, RefreshOrder перезаполняет строки. Refresh обновляет результат и текущий ход. Поля Acting, Round и Slots показывают карты, Card Rank и Card Suit опциональны.

### [SettingsPanel.cs](../Assets/Scripts/UI/SettingsPanel.cs)

Canvas. Field открывает параметры поля, RefreshBoard читает значения, Board отправляет изменение. Center возвращает камеру, CameraPanel показывает её параметры, Speed меняет скорость. Display открывает параметры вида, ShowNames и ShowDice переключают показ. Objects строит список, Title получает название, Object выбирает ID, RefreshObject обновляет открытые свойства, Edit передаёт изменение. Ссылки на панели и подписи меняйте здесь.

### [Windows.cs](../Assets/Scripts/UI/Windows.cs)

Заголовок Header каждого окна. OnPointerDown поднимает окно, OnBeginDrag запоминает начало, OnDrag учитывает масштаб Canvas, Clamp оставляет окно на экране. Show открывает, Hide закрывает, Fold сворачивает Body. Назначьте Frame, Content, Close и Minimise. В этом же файле CanvasControls.Show меняет активность, Value обновляет TMP, Mark подсвечивает кнопку, Position ограничивает панель краями. RowList.Begin начинает список, Add заполняет или копирует готовую строку, End скрывает лишние строки. Укажите Content, Prefab и Empty у владельца списка.

### [DataRow.cs](../Assets/Scripts/UI/DataRow.cs)

Префабы *Row в Assets/Table/Canvas. Bind устанавливает Label, Primary Text и действие. Primary вызывает действие выбранной строки по событию Button. В SlotsRow метод MarkTurn меняет цвет фона и назначает действие исключения. Secondary вызывает его. Для журнала достаточно Label.

### [ToolIcons.cs](../Assets/Scripts/UI/ToolIcons.cs)

Кнопки Toolbar. OnPointerEnter показывает Hint из Inspector через Desk. OnPointerExit и OnDisable вызывают Clear для скрытия подсказки.

## Физический показ костей


### [Dice3D.cs](../Assets/Scripts/Presentation/Dice3D.cs)

GameSystems. Roll принимает грани. PrefabFor выбирает готовую модель, Spawn создаёт её на свободном месте, Update ждёт покоя либо Timeout и показывает результат. Clear удаляет только экземпляры броска. В Inspector задайте модели, Places, Drop Height, звуки и время.

### [DicePhysics.cs](../Assets/Scripts/Presentation/DicePhysics.cs)

Компонент вручную собранного Prefab. Throw даёт начальное движение Rigidbody, OnCollisionEnter запускает Audio Source. Ready проверяет готовность, ShowResult фиксирует грань. Настройка Rigidbody, Collider, Physics Material и звука описана ниже.

### [DiceData.cs](../Assets/Scripts/Presentation/DiceData.cs)

Таблицы направлений граней импортированных моделей. Direction находит направление, FaceUp вычисляет поворот к камере. При замене меша сначала сопоставьте номера на нём с таблицей.

## Инструменты редактора, тесты и шаблон


### [SmokeBuild.cs](../Assets/Editor/SmokeBuild.cs)

Assets/Editor. Команда Build собирает Development Build Menu и Game в Builds/Smoke. Не прикрепляется к сцене.

### [SmokeScenario.cs](../Assets/Tests/SmokeScenario.cs)

Assets/Tests. Включается только в Development Build с ключом -swadeSmoke. Begin запускает проверку. Start воспроизводит сценарий. CaptureTargets и Resolution готовят размер кадра, Shot пишет снимок. Point, Center, Click и Press имитируют мышь и клавиши. CheckBoardInput проверяет инструменты, ScreenAt проецирует координаты. Fail считает ошибки, Update следит за тайм-аутом. В обычной игре не запускается.

### [GameSceneTests.cs](../Assets/Tests/EditMode/GameSceneTests.cs)

Test Runner. TableControlsAndHandlesExistBeforePlay открывает сохранённую сцену. CheckListener проверяет цель и аргументы кнопки, CheckBoardReferences проверяет обязательные ссылки в Inspector.

### [TableTests.cs](../Assets/Tests/EditMode/TableTests.cs)

Setup создаёт стол для теста. OnlyOwnerAndHostCanMoveUnlockedPiece проверяет права, DeckHas54UniqueCardsInOrder состав колоды, CellSizeAndEdges границы, DealWithoutReplacementAndHideDeck отсутствие повторов и закрытость колоды. SelectionTurnAndRemoval проверяет ход и удаление. SavedTableRestoresNamesOwnersDeckAndPose проверяет восстановление и отказ при повреждении.

### [IntegrationTests.cs](../Assets/Tests/EditMode/IntegrationTests.cs)

EraserPreservesLockedLinesAndObjects проверяет ластик, PoseIsSpatialAndRequiresHost перемещение карт и декораций, RemoteMapIsCachedAndHiddenObjectsDisappear загрузку карт, скрытие и обмен бросками. Локальный Until прокачивает очередь до выполнения условия.

### [DiceTrayTests.cs](../Assets/Tests/EditMode/DiceTrayTests.cs)

MixedRollUsesServerRandomAndCountsD100Once проверяет общую сумму, RejectsInvalidSelectionBeforeRolling отбраковку набора, PercentilePairRepresentsEveryNumber разложение d100, ImportedDiceHaveGeometryAndDistinctUpwardFaces импорт и грани, SoundClipsAreImported наличие звуков.

### [BoardTextureGenerator.cs](../Assets/Textures/BoardTextureGenerator.cs)

Прежняя ручная команда Unity Editor в Assets/Textures. Generate сохраняет текстуру старого стола. К игровой логике не подключается. Для защиты и настройки сетки запускать её не нужно.

### [Readme.cs](../Assets/TutorialInfo/Readme.cs)

Стандартный ScriptableObject шаблона Unity в TutorialInfo. Хранит заголовок, значок и разделы документации. Игровых методов нет.

### [ReadmeEditor.cs](../Assets/TutorialInfo/Editor/ReadmeEditor.cs)

Стандартный Inspector шаблона. SelectReadmeAutomatically и SelectReadme выбирают справку, OnHeaderGUI, OnInspectorGUI и CreateInspectorGUI показывают её, ChainWithClass оформляет элементы, RemoveTutorial удаляет вводные материалы. Эти команды для игры не нужны.

## Как показать бросок в Unity

Откройте Assets/Scenes/Game.unity. Инструкция по ручной части находится в [DiceSetup.md](DiceSetup.md). Готовые исходники, расчёт и проверка передачи уже есть в проекте. Показывайте физику, звук, камеру и префабы как выполненную часть только после собственной настройки и прогона в Play.

## Короткое объяснение

«Пользователь выбирает типы костей кнопками. Ведущий случайно определяет отдельные значения и записывает сумму. Игроки получают одни и те же числа. У каждого участника Unity разыгрывает бросок на своём компьютере. Когда движение заканчивается, программа поворачивает кости нужными гранями вверх. Камера над лотком передаёт изображение в окно на Canvas».

## Порядок демонстрации

1. В Project раскройте Assets/PolyhedralDice/D6.gltf. Покажите импортированный Mesh и материалы корпуса и цифр. Данные из пары glTF и bin читает установленный в Unity импортёр glTFast. Код игры не читает вершины для построения формы.
2. Откройте D6.prefab в Prefab Mode. Покажите Mesh Filter, Mesh Renderer, Box Collider, Rigidbody, Physics Material на коллайдере, Audio Source и DicePhysics. Объясните, почему на D20 стоит Convex Mesh Collider. У D20 плоские грани расположены под разными углами, прямоугольный коллайдер даст неверное качение.
3. Покажите Hierarchy → DiceArea. У дна и бортиков есть неподвижные коллайдеры. DiceCamera смотрит сверху, в её маске выбран только слой Dice. В Inspector откройте DiceRT, затем Canvas/Windows/Dice/Body/TrayImage. У Raw Image должна быть та же текстура.
4. Выберите кнопку d6. В Button → On Click () покажите Canvas, Activity.ThrowDie и целочисленный параметр 6. На GameSystems покажите набор префабов и точки Places. В Project выберите Assets/DiceAudio и прослушайте оба клипа.
5. Через Menu создайте комнату. Добавьте d6, d6 и d20. Уберите одну d6. Нажмите «Бросить». Сравните числа на экране и сумму в журнале. Нажмите «Бросить» ещё раз. Случайно может повториться то же число.
6. Попробуйте D100. Объясните, что для результата 100 обе модели показывают ноль. Если доступен второй процесс с той же версией, покажите совпадение итогов. Закройте окно, перетащите модель из библиотеки и поверните её через Q. Для декорации покажите оси G и кольца T.

## Слова, которые стоит объяснить своими словами

| Термин | Где увидеть и что он делает |
| --- | --- |
| GameObject, Transform | Объект в Hierarchy и его положение, поворот, масштаб. У ребёнка координаты задаются относительно родителя |
| Component, MonoBehaviour | Компонент добавляет объекту поведение. MonoBehaviour позволяет использовать вызовы Unity, например Update и OnCollisionEnter |
| SerializeField | Unity сохраняет поле вместе с компонентом. Оно видно в Inspector, даже когда в C# объявлено private |
| Prefab, Instantiate, Destroy | Prefab хранит готовую настройку в Project. Instantiate создаёт копию в сцене. Destroy удаляет экземпляр при очистке, исходный файл остаётся |
| Mesh Filter, Mesh Renderer, Material | Первый хранит ссылку на форму, второй рисует её. Материал задаёт вид поверхности и текстуры |
| Rigidbody, Collider, Physics Material | Rigidbody отвечает за движение под действием физики, Collider задаёт форму контакта. Physics Material задаёт трение и упругость. Use Gravity включает падение, Is Kinematic передаёт контроль над позой коду |
| Audio Clip, Audio Source | Первый хранит запись, второй проигрывает её. PlayOneShot запускает звук отдельного события |
| Layer, Camera, Render Texture | Слой отбирает объекты. Камера проецирует вид на текстуру в памяти, которую можно показать в интерфейсе |
| Canvas, Raw Image, TextMesh Pro | Canvas содержит экранные элементы. Raw Image показывает текстуру камеры. TMP отображает выбранные кости, отдельные числа и итог |
| Button, UnityEvent | Компонент Button вызывает событие On Click. Получатель и аргумент видны в Inspector |
| Raycast | В игре BoardPicker проводит луч из Camera через курсор. Ground находит точку на плоскости поля, Pick определяет объект с коллайдером |
| Animator, Animator Controller | Animator проигрывает клипы модели, контроллер содержит состояния и переходы. Текущие персонажи по-прежнему используют Figure.cs. Переходы персонажей в этой задаче не менялись |

## Где читать код броска

Все пути ниже отсчитываются от Assets/Scripts. Важны три места в редакторе. Кнопки находятся под Canvas/Windows/Dice/Body, Dice3D висит на GameSystems, а DicePhysics прикрепляется к каждому префабу.

### UI/Activity.cs на Canvas

- OpenTray открывает окно с помощью компонента Windows на Header.
- ThrowDie получает количество граней, проверяет свободные места, добавляет одно число в список. Имя метода сохранено, так как оно уже записано в On Click существующих кнопок.
- RemoveDie убирает один экземпляр указанного типа. ClearDice очищает список, текст и местные экземпляры в лотке. Журнал комнаты сохраняется.
- DisplaySelection обновляет Formula. SelectionText соединяет обозначения через знак плюс.
- RollSelected передаёт копию списка в Room.Submit. Список сохраняется для повторного броска. Ведущий получает типы костей, не готовые значения.
- Refresh обновляет Result по полученной записи в категории «Кости».
- Другие методы Activity по-прежнему управляют журналом и инициативой. Их назначение описано в [руководстве по компонентам](UnityComponentsGuide.md).

### Core/TableDice.cs и передача результата

TableDice является обычным классом без объекта в Hierarchy. Supported проверяет семь допустимых типов, Space возвращает число мест для одного типа. Capacity задаёт предел лотка. Если менять предел, увеличьте и число мест в Inspector у всех участников.

В Core/Model.cs поле Command.diceSides хранит массив целых чисел. Для двух D6 и D20 это [6, 6, 20]. В Core/BoardCommands.cs метод Table.Apply узнаёт запрос tray и передаёт его в TableDice.Roll. Сначала проверяется весь набор. Затем для каждого типа выполняется random.Next(1, sides + 1). Верхняя граница исключается. Результаты кладутся в список Face, сумма и подробности попадают в журнал. Генератор System.Random уже существует на стороне ведущего. Для теста ему можно передать начальное значение.

Tens и Ones разбивают число на цифры. В C# деление целых отбрасывает дробную часть, а % даёт остаток. Для 37 выражение 37 / 10 % 10 даёт 3, выражение 37 % 10 даёт 7. На процентной модели цифре 3 соответствует 30. Для 100 оба остатка равны нулю.

Networking/Room.cs передаёт команду ведущему и рассылает изменения. Networking/Changes.cs переносит список граней. Board/BoardView.cs в Apply отправляет этот список в Dice3D.Roll, если 3D-показ включён. ClearDice вызывает очистку при смене кампании и отключении показа. UI/SettingsPanel.cs → ShowDice меняет локальный переключатель.

### Presentation/Dice3D.cs на GameSystems

- Roll удаляет предыдущие экземпляры и проверяет наличие мест. При отсутствии ручной настройки остаётся числовой результат. D100 создаёт два разных D10. Результат в журнале у них общий.
- PrefabFor выбирает ссылку по количеству граней. Для D100 отдельной модели нет.
- Spawn берёт позицию очередного места и поднимает её на Drop Height. Создаёт готовый префаб со случайным начальным поворотом и вызывает Throw.
- Update во время броска проверяет остановку Rigidbody. Если хотя бы одна кость ещё движется, метод ждёт следующий кадр. По истечении Timeout ожидание заканчивается.
- Clear отключает и удаляет только созданные экземпляры. Новый бросок заменяет предыдущий визуальный показ. Записи всех бросков остаются в журнале.

### Presentation/DicePhysics.cs на каждом prefab

- Ready проверяет наличие динамического Rigidbody и гравитации. Физические параметры, форму, материалы и звук вы указываете в Inspector.
- Throw запоминает конечную позицию и поворот. AddForce сообщает горизонтальную скорость, AddTorque придаёт вращение. Используется ForceMode.VelocityChange, поэтому начальное изменение скорости не зависит от массы. Дальше движение рассчитывает физический движок Unity.
- OnCollisionEnter реагирует на начало контакта. Слабые и слишком частые удары отбрасываются с помощью Minimum Impact и Impact Pause. Остальные запускают Impact Sound через PlayOneShot.
- Stopped читается из Rigidbody.IsSleeping. ShowResult включает Is Kinematic и ставит модель в итоговое положение на высоте Resting Height. До этого момента движением управляет физика. Это явно видимый переход к показу результата.

### Presentation/DiceData.cs

Таблицы содержат локальные направления уже напечатанных чисел, без вершин и треугольников. Direction берёт соответствующее направление. У D4 используется вершина. FaceUp совмещает направление с вертикалью лотка, а верх цифры с направлением вдоль экрана. Quaternion хранит поворот. Сначала обратный поворот переводит выбранную грань в исходную ориентацию, затем второй поворот совмещает её с видом камеры. Если поменять модель с другой нумерацией, потребуется проверить таблицу.

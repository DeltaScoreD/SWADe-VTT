# Настройка стола в Unity 6000.6.3f1

## Первый запуск

1. Откройте C:\Project\SWADe-VTT на ветке simplification/unity-vtt. Если Game была открыта во время обновления и есть несохранённая работа, сначала сохраните её отдельной копией через Save As. Откройте с диска Assets/Scenes/Game.unity. Дождитесь компиляции. Не сохраняйте старую открытую иерархию поверх обновлённой сцены.
2. При выключенном Play найдите GameSystems, Board, Camera, Tools, Canvas и EventSystem. В GameSystems → Session Data Check укажите Main Camera = Camera, Model Catalog = Assets/Table/Catalog.asset, Interface Controller = Canvas и Camera Controller = Camera. Ссылки уже сохранены. Cell Size = 1, диапазон 0.5–2. Значение ведущего применяется при создании стола. При загрузке восстанавливается значение из файла.
3. В Board/Grid оставьте Mesh Filter с Grid.asset и включённый Prefer Scene Mesh. На Tools/Selection должны быть Token Selection, Token Movement и Token Rotation. На Tools → Board Input проверьте Drag Threshold Pixels = 4. Ссылка Ruler нужна отдельной линейке.
4. В File → Build Profiles → Scene List проверьте Menu первой и Game второй. Запуск из Menu проверяет реальное подключение. Прямой запуск Game в новой сессии редактора поднимает локальный стол ведущего. Для демонстрации костей достаточно текстового броска. [Отдельная ручная сборка лотка](FirstD6.md).

## Canvas и Inspector

Окна скрыты до вызова. В Edit Mode временно включите нужный объект окна, нажмите F в Scene, используйте Rect Tool. Перед сохранением верните исходную активность. События уже сохранены в сцене. Проверяйте существующую строку Button → On Click (), не добавляйте второй вызов.

| Путь от Canvas | Объект события | Метод |
|---|---|---|
| Selection/Имя, Жест, Облик, Ещё | Selection | ContextMenuController.RenameToken, PlayAttack, ToggleGear, OpenProperties |
| Selection/+45°, Удалить | Tools/Selection | TokenRotation.RotateSelected, TokenSelection.DeleteSelectedTokens |
| Windows/Note/Body/Применить | Canvas | Desk.PlaceNote |
| Windows/Session/Body/Host/Инициатива | Canvas | Desk.Battle |
| Initiative Strip/Round/Раунд | Canvas | Activity.Order |
| Initiative Strip/Cards/Далее | Canvas | Activity.Turn со строкой next |
| Windows/Initiative/Body/Host/Добавить | Canvas | Activity.AddSelected |
| Windows/Initiative/Body/Host/Раздать карты | Canvas | Activity.Turn со строкой start. После первой раздачи подпись меняется на «Новый раунд» |
| Windows/Initiative/Body/Host/Сбросить | Canvas | Activity.Turn со строкой end |
| Windows/Dice/Body/d6, Бросить, Очистить | Canvas | Activity.ThrowDie с целым числом 6, RollSelected, ClearDice |

У PlayersRow, FilesRow, ObjectsRow и SlotsRow основная кнопка вызывает DataRow.Primary с корня префаба. Для SlotsRow кнопка «Убрать» вызывает DataRow.Secondary. До Play не заполняйте Content вручную. [Настройка и проверка инициативы](Initiative.md).

**Если нужна отдельная светлая карточка.** В сцене уже работает компактная строка TMP. Можно заменить её карточкой вручную, без изменения скриптов.

1. Включите Canvas/Initiative Strip и Cards. Текст «Фигурка» оставьте в Activity → Acting. У него и у текста «Запись» в Assets/Table/Canvas/SlotsRow.prefab включён Rich Text. Для тёмного фона используются красный и светлый знаки.
2. Внутри Cards добавьте UI → Image с именем Card, без исходной картинки, цвет #F4EADB. Снимите Raycast Target. Добавьте Layout Element, Preferred Width 62 и Preferred Height 56. Поставьте Card перед «Фигурка» в порядке детей.
3. В Card добавьте два TextMeshPro - Text (UI), назовите Rank и Suit. Выровняйте по центру. Для Rank задайте верхнюю половину родителя, размер 18, для Suit нижнюю половину, размер 22. Шрифт скопируйте из «Фигурка». Отключите Raycast Target. Проверьте A, 10, Joker и ♠ ♥ ♦ ♣.
4. Перетащите Card из Hierarchy в Assets/Table/Canvas, оставьте один экземпляр в сцене. На Canvas → Activity перетащите дочерние TMP в **Card Rank** и **Card Suit**. При двух назначенных ссылках код выводит чёрный и красный на светлой карточке, имя остаётся в Acting. Если карточка не нужна, оставьте оба поля пустыми. Отключите Initiative Strip перед сохранением.
5. Кнопка «Новый раунд» уже есть. Нажмите её для досрочной раздачи. После последнего хода следующий раунд также начнётся автоматически.

## Animator и префабы

1. В Project откройте Assets/Table/Prefabs/Knight.prefab. На корне проверьте Collider. Найдите вложенный Animator и его Controller в Assets/Table/Animations. Снимите Apply Root Motion. За позицию на столе отвечает перетаскивание. Контроллеры в Assets/Menu оставьте без изменений.
2. Откройте Window → Animation → Animator. В исходных девяти контроллерах есть Idle, Walking_A и 1H_Melee_Attack_Chop. Они уже вызываются через стандартный Animator. До ручной настройки оба новых параметра оставьте отсутствующими.
3. Для переходов в графе выберите Idle → Set as Layer Default State. Создайте Parameters → Bool **IsMoving** и Trigger **Attack**. Создайте через Make Transition связи Idle → Walking_A с IsMoving true и Walking_A → Idle с IsMoving false. Снимите Has Exit Time, задайте Transition Duration 0.1 с Fixed Duration. У клипов ожидания и ходьбы проверьте Loop Time, если параметр доступен в импортере.
4. Создайте Any State → 1H_Melee_Attack_Chop. Условие Attack, Has Exit Time и Can Transition To Self выключены. Для обратной связи в Idle включите Has Exit Time, Exit Time 0.9, Duration 0.08, без условий. Сохраните контроллер. При наличии обоих параметров Figure передаёт управление переходам. Не оставляйте два параметра без графа.
5. Проверьте на одной модели, затем повторите для остальных контроллеров. В Play выберите Animator именно у экземпляра в Board/Tokens. Перетащите модель, остановите, нажмите «Жест». Проверьте возврат в Idle. «Облик» меняет видимость аксессуара без расчёта характеристик.

## Расширение проекта

Для новой модели создайте вручную Prefab с Collider и вложенным Animator, добавьте элемент в Catalog.asset с Kind token и уникальным Key. Повторите плитку в обеих ветках библиотеки на странице «Модели», укажите тот же Key, ссылку Library на Canvas, Preview и подпись. Добавьте её в массив Models соответствующего Shelf. Для нового окна скопируйте существующий контейнер с Header и Body, проверьте ссылки Windows на собственные Frame, Content, Close, Minimise. Для простой кнопки достаточно Windows.Show на заголовке нового окна. [Остальные ссылки и инструкция по инструментам](UnityComponentsGuide.md).

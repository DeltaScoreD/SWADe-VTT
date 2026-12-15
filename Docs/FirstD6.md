# Первый бросок D6 в Unity

Цель занятия — собрать один кубик в существующей Game и получить одинаковое число на его верхней грани и в подписи. Для этой проверки достаточно одного префаба, одной точки и существующих кнопок. После неё переходите к [полному лотку на восемь мест](DiceSetup.md).

## 1. Проверьте расчёт до сборки

Откройте Assets/Scenes/Game.unity. Нажмите Play → «Кубики» → d6 один раз → «Бросить». Должно появиться число от 1 до 6. Остановите Play. Если число есть, кнопки и ведущий уже связаны. Физическая часть появится после следующих шагов.

Все постоянные изменения ниже делайте с выключенным Play. Начальные значения рассчитаны для масштаба родителей (1, 1, 1).

## 2. Лоток и звук

1. В Project создайте папку Assets/Table/Dice. В ней создайте Physics Material для 3D с именем DiceBounce. Выставьте Dynamic Friction 0.35, Static Friction 0.45, Bounciness 0.32. Для поверхности создайте отдельный Material с шейдером Universal Render Pipeline/Lit и тёмно-зелёным Base Map.
2. Через Layer → Add Layer назовите свободный пользовательский слой Dice. В Culling Mask корневой Camera исключите Dice.
3. В Hierarchy создайте пустой DiceArea с Position (0, −100, 0). Под ним создайте пустой DiceTray с нулевыми локальными положением и вращением. Внутри DiceTray создайте пять Cube. Для каждого оставьте Box Collider, выключите Is Trigger, назначьте DiceBounce в поле Material коллайдера. На Floor перетащите зелёный материал в Mesh Renderer. Дно и борта остаются неподвижными без Rigidbody.

| Cube | Local Position | Local Scale |
| --- | --- | --- |
| Floor | (0, −0.1, 0) | (8, 0.2, 4) |
| Left | (−4.1, 1.25, 0) | (0.2, 2.5, 4.4) |
| Right | (4.1, 1.25, 0) | (0.2, 2.5, 4.4) |
| Near | (0, 1.25, −2.1) | (8, 2.5, 0.2) |
| Far | (0, 1.25, 2.1) | (8, 2.5, 0.2) |

4. Внутри DiceArea создайте пустой Places, в нём пустой P1. У обоих Transform → Reset. Для первого броска P1 находится ровно в центре пола. Позже сдвинете P1 в левый верхний угол.
5. Внутри DiceArea добавьте Point Light в (−1, 4, −1), Range 10, Intensity 8 как стартовое значение. Добавьте пустой ThrowAudio с Audio Source. Снимите Play On Awake и Loop, поставьте Spatial Blend 0 и Volume 0.45.

## 3. Камера и проверка изображения

1. В Assets/Table/Dice создайте Render Texture с именем DiceRT и размером 1024 × 512. Внутри DiceArea добавьте Camera с именем DiceCamera. Удалите Audio Listener только с новой камеры. Оставьте Tag = Untagged.
2. У DiceCamera выставьте Local Position (0, 8, 0), Rotation (90, 0, 0), Orthographic, Size 2.1, Near 0.1, Far 15, Culling Mask = Dice. Укажите DiceRT в Output → Output Texture. У DiceArea поставьте Layer = Dice и примените к дочерним объектам.
3. Включите Canvas/Windows/Dice и Body для редактирования. В Body добавьте UI → Raw Image с именем TrayImage, Texture = DiceRT, цвет белый, Raycast Target выключен.
4. Используйте свободное место в нижней строке существующего окна. У обоих элементов в таблице выберите якоря Top Left и Pivot (0, 1). У подписи оставьте прежний компонент TMP и ссылку Activity → Result.

| Объект внутри Body | Pos X | Pos Y | Width | Height |
| --- | ---: | ---: | ---: | ---: |
| TrayImage | 20 | −239 | 280 | 140 |
| Результаты сохраняются в журнале | 312 | −239 | 266 | 140 |

Проверьте, что видите дно лотка. Скрытый лоток на основной камере и видимое дно в Raw Image означают, что маски настроены правильно. Если в Edit Mode текстура ещё не обновилась, сохраните сцену и проверьте её в Play. Перед продолжением выйдите из Play.

## 4. Префаб D6

Создайте пустой D6 под DiceArea. Position (0, 1, 0), Rotation (0, 0, 0), Scale (0.92, 0.92, 0.92). У самого D6 обязательно проверьте Layer = Dice.

| Компонент на D6 | Настройка в Inspector |
| --- | --- |
| Mesh Filter | Раскройте Assets/PolyhedralDice/D6.gltf, перетащите D6_OptimizedMesh в Mesh |
| Mesh Renderer | Materials → Size 2. Слот 0 — Dice_Recess_BlackRed_UV_PBR, слот 1 — Antique_Gold_UV_PBR |
| Box Collider | Center (0, 0, 0), Size (0.735, 0.735, 0.735), Material = DiceBounce, Is Trigger выключен |
| Rigidbody | Mass 0.1, Linear Damping 0.15, Angular Damping 0.65, Use Gravity включён, Is Kinematic выключен, Constraints свободны |
| Audio Source | Play On Awake и Loop выключены, Spatial Blend 0, Volume 0.25 |
| DicePhysics | Body = Rigidbody с D6, Impact Source = Audio Source с D6, Impact Sound = Assets/DiceAudio/chip-lay-1.ogg, Resting Height 0.34. Остальные поля оставьте исходными |

**Почему важно взять Mesh из раскрытого файла.** У исходного объекта D6.gltf уже есть небольшой наклон. Направления чисел в DiceData.cs указаны для сетки при нулевом вращении. Сама сетка и материалы импортированы из архива.

Для проверки падения оставьте D6 в сцене и на один запуск нажмите Play. Откройте «Кубики». Временный D6 должен упасть под действием гравитации и удариться о дно. Кнопку броска пока не нажимайте. Остановите Play.

Перетащите D6 из Hierarchy в Assets/Table/Dice. Убедитесь, что в Project появился D6.prefab. Удалите из Hierarchy временный экземпляр. В начале игры на дне теперь пусто.

## 5. Связи и контрольный бросок

1. В GameSystems найдите существующий Dice3D. Перетащите **из Project** D6.prefab в D6. У Places выставьте Size 1 и перетащите **из Hierarchy** P1 в Element 0. Drop Height 1.4, Timeout 4. Throw Source = Audio Source объекта ThrowAudio, Throw Sound = Assets/DiceAudio/dice-throw-1.ogg.
2. В Board → Board View поле Dice должно указывать на GameSystems. В Canvas → Activity проверьте Tray = Dice/Header, Expression = Dice/Body/Formula, Result = прежняя подпись результата.
3. У Dice/Body/d6 в Button → On Click () уже назначен Canvas → Activity.ThrowDie(int), значение 6. У кнопки «Бросить» назначен Activity.RollSelected(), у «Очистить» назначен Activity.ClearDice(). Оставьте по одному вызову.
4. Верните окно Dice в исходное скрытое состояние. Сохраните сцену Ctrl+S. В Play нажмите «Кубики», один раз d6 и «Бросить». Повторяйте только «Бросить». Второе нажатие d6 добавляет вторую кость, которая потребует второго места.
5. Во время броска выберите D6(Clone) в Hierarchy. Сначала Rigidbody свободно движется. После остановки или через 4 секунды включается Is Kinematic, кубик возвращается в центр и показывает рассчитанное число. Если остаётся только текст, проверьте Places, поле D6 и галочки Rigidbody в Prefab Mode.

**Как объяснить преподавателю.** Ведущий определяет число до начала движения. Instantiate создаёт копию готового D6. AddForce и AddTorque задают начальное движение. Дальше Unity рассчитывает падение, трение и контакт со стенками. OnCollisionEnter запускает звук. После остановки ShowResult устанавливает согласованную грань. Animator для броска не требуется. У персонажей переходы анимаций настраиваются отдельно.

Для перехода к полному набору используйте разделы 5–8 [DiceSetup.md](DiceSetup.md). Замените координаты P1 и раскладку TrayImage и подписи на значения для восьми мест.

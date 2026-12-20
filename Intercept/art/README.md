# Игровые ресурсы 0.41.0

Обычная [сборка](../../README.md#как-перенести-игру-на-другой-пк) использует готовые ресурсы из Git. Все файлы доступны после одного клонирования. Редакторы графики и голосовые модели нужны только для изменения исходных материалов.

[Мастерская](../../Dev/README.md) хранит исходные .sculta и .glb семи модулей. Для игры уже подготовлены сетки и анимации в `Intercept/assets/gallery.mesh` и профили падений в `Intercept/assets/fall-profiles.json`.

## Как проверить копию

В корне исходников этой версии выполните блок в PowerShell. Он сверит 35 файлов со [списком SHA-256](../../resources-0.41.0.sha256). Для всей истории Git дополнительно выполните `git fsck --full`. Если вы уже изменили ресурсы, контрольные суммы этих файлов будут отличаться.

```powershell
$items = Get-Content -LiteralPath .\resources-0.41.0.sha256
if ($items.Count -ne 35) { throw "Incomplete resource list" }
foreach ($row in $items) {
    $expected, $file = $row -split '  ', 2
    $actual = Get-FileHash -LiteralPath $file -Algorithm SHA256 -ErrorAction Stop
    if ($actual.Hash -ne $expected) { throw "Mismatch in $file" }
}
"Verified $($items.Count) resources"
```

## Где что лежит

| Материалы | Расположение | Как редактировать |
| --- | --- | --- |
| Три карты «Перехвата» и планы | [Intercept/assets](../assets) | В [tools](../tools) находятся build_port.py, build_glacier.py и build_foundry.py. Они используют также генератор из Contour26. |
| Две арены «Контура 26» и планы | [Contour26/assets](../../Contour26/assets) | [build_relay_yard.py](../../Contour26/tools/build_relay_yard.py) и [build_amber_court.py](../../Contour26/tools/build_amber_court.py) |
| Портреты, меню, виды карт | [advisors.png](../assets/advisors.png), [maps.png](../assets/maps.png), [port.png](../assets/port.png) | PNG используются в EXE. Вывод в nanoCAD отличается. |
| Корпус «Призмы» | [Prism.blend](Prism.blend) и [prism.mesh](../assets/prism.mesh) | Сцена Blender и готовая геометрия для двух версий игры |
| Остальные объекты, техника, эффекты, материалы и интерфейс | [Исходники игры](../src), [общие модули](../../Contour26/src), [отрисовка EXE](../../InterceptDemo) | Геометрия и оформление создаются игровым кодом. Сохраняйте все три каталога вместе. |
| Значок окна и ярлыка | [Intercept.svg](../../InterceptDemo/Intercept.svg) и [Intercept.ico](../../InterceptDemo/Intercept.ico) | Для преобразования SVG в ICO предусмотрен [icon.cjs](../tools/icon.cjs) с Node.js и sharp. |
| Радиосообщения EXE | [voices-ru.bin](../assets/voices-ru.bin) | В архиве 72 готовые реплики. Повторный синтез выполняет [render_radio.py](../tools/render_radio.py) с внешними моделями Piper. Ссылки на модели приведены в [THIRD-PARTY.txt](../../THIRD-PARTY.txt). |
| Просмотр записей | [review.html](../assets/review.html) | Шаблон встроен в игру. Каждая партия записывается локально. |

## Как заново экспортировать модель

Сохраните изменения в копии сцены и выполните из корня проекта в PowerShell с доступным в PATH Blender 5.3. Команда обновит `Intercept/assets/prism.mesh`. Для проверки исходной версии экспорт должен дать 496 треугольников, из которых 376 используются на стандартном уровне детализации.

```powershell
blender -b --factory-startup --disable-autoexec Intercept/art/Prism.blend --python-exit-code 1 --python Intercept/tools/prism_blender.py -- --export
```

При переносе на другой компьютер можно оставить готовые файлы карт и модели без изменений. Для проверки генераторов запускайте их в отдельной копии, поскольку они записывают результат поверх файлов в папках assets. Личные повторы, настройки, установленная программа nanoCAD и её SDK хранятся отдельно.

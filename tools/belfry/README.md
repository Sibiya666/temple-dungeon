# Модели Звонницы

В `assets/belfry` лежат игровые модели рубаки, шамана и Стража. Это отдельный набор проекта для локальной разработки. Остальные каталоги с исходными ассетами комнаты по-прежнему исключены из Git, кроме двух авторских сцен Blender. Не переносите в набор исходные FBX, старые GLB или библиотеки клипов Mixamo.

Рубака и шаман используют геометрию, риги и карты Tripo A из локального проекта Dialoid с концептами Venice. Геометрия Стража создана в Baku 0.6.0 и Blender 5.3.0. На риг рубаки привязаны 40 новых деталей, 15 848 треугольников и пять материалов. Условия исходных ассетов учтены в локальном `assets/LICENSES.md`. Коммерческая поставка отдельно не проверялась.

Каждый GLB содержит 65 костей и шесть клипов из `game/Room/BelfryMotion.cs`. Скелетные движения рассчитываются с шагом 25 мс. В игре библиотека `room` создаётся для каждого экземпляра. Длина шага учитывает скорость из `BelfryEncounter`. Ключ контакта расположен на 70% длительности атаки.

| Движение | Клип | Начальный кадр в warden-motion.blend |
|---|---|---:|
| Стойка | zombie_idle | 1 |
| Шаг | zombie_walk | 106 |
| Удар | zombie_attack | 133 |
| Заклинание | hero_cast | 194 |
| Реакция | hit_react | 278 |
| Падение | belfry_fall | 292 |

## Проверка

Из корня репозитория в PowerShell с Godot .NET в переменной `$Godot` выполните

```powershell
& ./tools/sync_assets.ps1
dotnet build game
& $Godot --headless --path game --import
& $Godot --headless --path game -- --selftest --belfry-models
```

## Изменение моделей

Сцены `assets/rogachi/warden.blend` и `assets/rogachi/warden-motion.blend` открываются в Blender. Во второй сцене 18 управляющих узлов с ключами движения и материалы Cycles. В игровом рендере используются материалы Godot.

Для повторной сборки в Baku запускайте скрипты в новой сессии. Корень скриптов и параметр `out` должны указывать на абсолютный путь к `assets/rogachi`. Сначала `warden.js` создаёт геометрию и `warden-parts.json`. Для новой привязки нужен локальный проект spike-3d и исходный `assets/rogachi/rogach.glb`. Запустите `& $Godot --headless --path spike-3d --script "$PWD/tools/belfry/bind_warden.gd"`. Затем экспортируйте позы и локальные ключи из игровых ригов.

```powershell
$env:DIALOID_BELFRY_POSES = "$PWD/assets/rogachi/warden-poses.json"
$env:DIALOID_BELFRY_TRACKS = "$PWD/assets/rogachi/tracks"
& $Godot --headless --path game -- --selftest --belfry-models
$env:DIALOID_BELFRY_POSES = $null
$env:DIALOID_BELFRY_TRACKS = $null
```

Запустите `motion.js` и `studio.js` в той же сессии Baku. Для упаковки игровых файлов из трёх локальных исходных GLB в `assets/rogachi` выполните `node tools/belfry/pack.mjs`, затем повторите проверку. Упаковщик заново собирает двоичные данные только из мешей, скелетов, текстур и шести экспортированных движений.

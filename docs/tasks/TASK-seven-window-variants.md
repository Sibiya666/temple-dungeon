# TASK-seven-window-variants: семь окон по Tower05

Статус: done — семь статических макетов, включая исправленный Ascendancy с графом и собственными иконками
Исполнитель: dialoid-technical-artist /root/seven_ui
Цель: семь визуальных вариантов существующих разделов в оформлении принятой Башни.
Основа: запрос владельца, точный присланный Tower05, main9a5f95c, ART_DIRECTION.
Зависимости: существующие Venice-задники. Beads: dialoid-mi7 — claimed; assignee Alex Bliznecov.
Разрешённые файлы: docs/art/ui-styleguide/2026-11-10-seven-windows/ и эта карточка.
Не входит: платный CLI/API, покупки, runtime-перенос, изменение gameplay, чужие WIP, коммит. Разрешены 7 встроенных GPT imagegen вызовов для собственных иконок существующих узлов.
Критерии готовности: 7 PNG 1600×900, обзорный лист, локальный просмотрщик, воспроизводимый исходник, происхождение, независимое ревью.
Проверка: build-variants.ps1 и авторский просмотр всех основных PNG. Экранную проверку и независимое ревью проводит интегратор.
Ревью: APPROVE — dialoid-ui-curator /root/seven_ui_review ([UI-REVIEW](../art/ui-styleguide/2026-11-10-seven-windows/UI-REVIEW.md)) и dialoid-art-curator /root/seven_art_review ([ART-REVIEW](../art/ui-styleguide/2026-11-10-seven-windows/ART-REVIEW.md)), 2026-11-10. Интегратор /root просмотрел все 7 окон в IAB; runtime не проверялся.
Результат: семь PNG, meter-confirm.png, overview.png, index.html, build-variants.ps1, README.md. Только статические макеты; игровые команды не реализованы.






Исправление владельца: Ascendancy — настоящий граф с 7 индивидуальными иконками (berserk_frenzy, insatiable, blood_feast, reckless, whirl_rage, flesh_rend, battle_trance), start→notable ×6. Сохранены оригиналы, точные ID, промпты, утверждённый Venice-референс, provenance, экспорты64/32/24 и размерный лист. Runtime не изменён. Повторные UI+art ревью APPROVE, интегратор /root посмотрел финальный кадр и галерею asc-tree2 на экране. Beads dialoid-mi7 closed: correction complete/static only.

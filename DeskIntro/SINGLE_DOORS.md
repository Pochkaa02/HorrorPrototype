# Одинарные двери

В доме девять одинарных дверных блоков: одна входная дубовая филёнчатая и восемь межкомнатных из ясеня. Все используют скачанную геометрию и встроенные PBR-карты. В каждой сборке одна петлевая ось; створка, ручки и замок двигаются вместе, рама остаётся на месте. Задняя фурнитура получена отражением оригинальных деталей модели.

Источники Innerscene, CC0 1.0:

- Входная Panel Entry Door: https://www.innerscene.com/tools/library/3d-parts/panel-panel-entry-door-c7a6a51c
- Межкомнатная Flush Interior Door: https://www.innerscene.com/tools/library/3d-parts/flush-flush-interior-door-9f1bd691

Оригинальные GLB, извлечённые текстуры, лицензии и преобразованные меши находятся в `Assets/Art/SingleDoors`. Префабы: `Assets/Resources/HouseModels/SingleEntryDoor.prefab` и `SingleInteriorDoor.prefab`.

Повторный импорт: запустить `python3 Tools/import_single_doors.py` (нужен Pillow), затем в Unity `Tools > House > Import single doors`. Импорт в batchmode завершает проверочный редактор после сохранения ассетов; запуск через меню оставляет редактор открытым.

Крыльцо развёрнуто на 180° в `HouseArchitecture.Entrance`: ступени обращены к дорожке, задняя сторона навеса — к дому. Дверь с ключом, дверь подсобки, события и сохранённый прогресс используют прежние позиции и идентификаторы.

# Обстановка Mother House

Исходники рассчитаны на Blender 5.3. Из корня Mother House можно повторить экспорт выбранной комнаты. Каждая команда перезаписывает соответствующий .blend, Room.fbx и Finishes.json. При ручных правках в Blender сохраните отдельную копию.

```sh
blender -b --python-exit-code 1 -P ArtSource/Household/pantry.py
blender -b --python-exit-code 1 -t 8 -P ArtSource/Household/drapery.py
blender -b --python-exit-code 1 -P ArtSource/Household/bath.py -- Bath
blender -b --python-exit-code 1 -P ArtSource/Household/bath.py -- Guest
blender -b --python-exit-code 1 -P ArtSource/Household/hall.py
blender -b --python-exit-code 1 -P ArtSource/Household/hearth.py
blender -b --python-exit-code 1 -P ArtSource/Household/keepsakes.py
```

План в миллиметрах, координаты X и Z по полу, затем высота. Верх плитки на 129 мм, доски на 75 мм. В Unity скрипт HouseholdRooms.cs разворачивает экспортированный FBX на 180 градусов и назначает материалы. Параметры износа и текстуры берутся из Laundry, рисунок дорожки использует орнамент ковра кабинета. Лестничный светильник, обшивка и перекрытие входят в Gallery. Геометрия ступеней и коллизии по-прежнему в MotherHouseCellarStairwell.

Интерактивные веник и швабра остаются в HouseCleaningPresentation. Точки уборки 6 и 9 смещены в проходы, номера целей в сохранениях не изменены. Занавеси зеркал выделены в Linen shroud. Эффект отражения и сюжетное снятие ткани реализуются отдельно.

## Проверка в движке

`RoomsVisualCheck.Run` снимает комнату и крупные планы с игровой камеры в пакетном режиме. Для проверки используется отдельная пустая сцена, загрузка сохранений отключена. Из папки Mother House при закрытом редакторе выполните

```sh
"$UNITY_EDITOR" -projectPath "$PWD" -batchmode -executeMethod RoomsVisualCheck.Run -logFile ../rooms.log
python3 Tools/quality.py test
```

Кадры сохраняются в соседней папке `episode-previews` под именами `Rooms-*.png`. Утилита перезаписывает свои предыдущие кадры. Префикс `Home_` связывает печатные текстуры с материалами. Оригиналы `HomeStitch.png` и `Grocer.png` хранятся в Resources вместе с FBX и упакованы в соответствующие файлы Blender.

В `Drapery.json` сохранены координаты ткани с симуляции Blender. Запуск `drapery.py` нужен при смене формы шкафчиков или расположения колец душевой шторы. После пересчёта нужно снова экспортировать обе комнаты через `bath.py`.

Для проверки шести сохранённых .blend из корня Mother House запустите `blender -b --python-exit-code 1 -P ArtSource/Household/check.py`. Скрипт проверяет UV и соответствие материалов таблицам Unity. Лучи из комнаты должны встречать ткань перед зеркалом, из чаши — решётку слива и керамику, с лестницы — перекрытие.

Файл `Gallery/Escapement.wav` создаётся командой `python3 ArtSource/Household/escapement.py`. Это монофонический цикл из двух синтезированных ударов для маятника с рабочей длиной 705 мм. В файле Gallery.blend стрелки и маятник разделены на группы. Unity устанавливает оси вращения по плану часов.

# Фотографии и клубные знаки · 1 августа 2026 года

В `registry.csv` — 137 записей. `asset_id` идентифицирует материал по типу, постоянному ключу объекта и декодированной ссылке. При замене фотографии новая ссылка создаёт новый ключ. При смене должности человека или арены историческую привязку сохраняют. Фото игрока связывается по `nhl_id`, сотрудника по `staff_id`, арена и эмблема по `org_id` организации на дату среза. Пустое поле означает отсутствие подтверждения.

| Объект | WebP с лицензией | Карточки Commons без файла | Только официальная ссылка |
|---|---:|---:|---:|
| Игроки, 35 уникальных NHL ID | 7 | 33 | 0 |
| Главные тренеры | 1 | 19 | 12 |
| Руководители | 1 | 0 | 0 |
| Арены | 0 | 32 | 0 |
| Клубная символика | 0 | 0 | 32 |

## Использование и атрибуция

- Только `licensed_webp` содержит файл. В `webp/` лежат девять реальных архивных фотографий. На фотографиях Мартина Сен-Луи и Джо Сакика запечатлена их игровая карьера. В кадре Копитара присутствует второй игрок. Форма на историческом фото не доказывает текущую принадлежность к клубу.
- Для каждой фотографии в `registry.csv` сохранены название, автор и строка атрибуции, источник, лицензия, условия и изменения. При показе или распространении приложите эти сведения и активные ссылки на карточку файла и лицензию. Перечень для девяти файлов приведён ниже. Каждый результат распространяется по лицензии исходной фотографии. Условия ShareAlike относятся к переработкам соответствующего снимка.
- Статус `candidate_only` означает, что известны условия автора на Commons, а сам файл в комплект не входит. Перед включением нужно сверить человека, кадрирование, версию файла, все условия страницы и права третьих лиц. Перечень включает выбранные записи из `../identity/portraits.csv`. Названия арен отражают срез, вывески на фото могут быть старыми.
- `reference_only` разрешает в рамках этой базы только переход к странице клуба или публикации о сотруднике. Автор, разрешение и лицензия конкретного снимка неизвестны. Для всех 32 эмблем указан официальный сайт клуба. Эмблемы и клубные изображения не скачиваются. См. [условия NHL](https://www.nhl.com/info/terms-of-service).
- Лицензия на фотографию сама по себе не подтверждает согласия человека на рекламное использование образа или прав на товарные знаки в кадре. Перед публичным выпуском игры требуется отдельная проверка контекста использования. См. [руководство Commons](https://commons.wikimedia.org/wiki/Commons:Reusing_content_outside_Wikimedia/en).

Для фотографий `event_date` — день съёмки, `published_at` — публикация рассматриваемой версии файла на Commons, `retrieved_at` — дата проверки. Для официальных сообщений о сотрудниках указаны даты события и сообщения. У справочных страниц клубов обе даты пусты. Ни одна дата фотографии не подменяет дату контракта или игровое событие.

## Воспроизведение

Из каталога `research/nhl` выполните одну из команд.

```powershell
python media/prepare.py --verify
python media/prepare.py --rebuild
python media/prepare.py --fetch
```

Первая команда выполняется без сети и дополнительных пакетов. Она проверяет покрытие клубов, должности и идентификаторы, допустимость статуса, размеры VP8L, SHA-256 и отсутствие лишних файлов. Вторая пересобирает снимки из локального кэша. Третья получает недостающие миниатюры только с [закреплённой версии Wikiscroll](https://github.com/retrohacker/wikiscroll/tree/b7f51b73dcd70e06807d8d385b13569f70ec35a2/output/images) при доступном интернете и запускает пересборку. Права сверены отдельно у каждого автора на Wikimedia Commons.

Для сборки использованы Pillow 13.0.0 и libwebp 1.6.0. Кэш исключён из Git. В автономном режиме можно поместить проверенные миниатюры по ссылкам `mirror_url` в `cache/` под именами из `file_path` без каталога. Для исходной миниатюры проверяются идентификатор Git blob, SHA-256 и размеры. `original_size` описывает оригинал Commons, `source_size` — полученную миниатюру, `output_size` — конечный файл. При расхождении хешей существующая фотография не заменяется.

Фотография масштабируется целиком с сохранением пропорций и центрируется на прозрачном холсте 224 × 300, без дорисовки. Это двойной размер поля 112 × 150 в `HockeyOffice/Office.cs` при `SizeMode.Zoom`. Движок и его загрузчик JPG не менялись. Перевод кандидата в комплект требует повторной проверки авторства, официальной лицензии, исходной версии, дат и хешей.

## Фотографии в комплекте

Все девять материалов прошли преобразование из миниатюры Wikiscroll в WebP с описанным выше масштабированием. В карточках источников указаны прежние изменения, в том числе кадрирование снимков Сен-Луи и Копитара и повышение резкости снимка Сен-Луи.

| Файл | Название и источник | Автор | Лицензия |
|---|---|---|---|
| [webp/8471214.webp](webp/8471214.webp) | [Alex Ovechkin 2018-05-21.jpg](https://commons.wikimedia.org/wiki/File:Alex_Ovechkin_2018-05-21.jpg) | Michael Miller | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| [webp/8471675.webp](webp/8471675.webp) | [Sidney Crosby 2019-01-06 1.jpg](https://commons.wikimedia.org/wiki/File:Sidney_Crosby_2019-01-06_1.jpg) | Michael Miller | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| [webp/8471685.webp](webp/8471685.webp) | [Kopitar2015.jpg](https://commons.wikimedia.org/wiki/File:Kopitar2015.jpg) | Kyle Geib | [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/) |
| [webp/8475166.webp](webp/8475166.webp) | [John Tavares 2018-03-03 19530.jpg](https://commons.wikimedia.org/wiki/File:John_Tavares_2018-03-03_19530.jpg) | Michael Miller | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| [webp/8476880.webp](webp/8476880.webp) | [Tom Wilson 2017-11-10.jpg](https://commons.wikimedia.org/wiki/File:Tom_Wilson_2017-11-10.jpg) | Michael Miller | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| [webp/8478402.webp](webp/8478402.webp) | [Connor McDavid 07042015.jpg](https://commons.wikimedia.org/wiki/File:Connor_McDavid_07042015.jpg) | Connor Mah | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) |
| [webp/8479318.webp](webp/8479318.webp) | [Auston Matthews 9.jpg](https://commons.wikimedia.org/wiki/File:Auston_Matthews_9.jpg) | Azadeh Kashani | [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) |
| [webp/martin-st-louis.webp](webp/martin-st-louis.webp) | [Martin St. Louis 2011-04-15.JPG](https://commons.wikimedia.org/wiki/File:Martin_St._Louis_2011-04-15.JPG) | Michael Miller | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) |
| [webp/joe-sakic.webp](webp/joe-sakic.webp) | [Joe sakic.jpg](https://commons.wikimedia.org/wiki/File:Joe_sakic.jpg) | Hakan Dahlstrom (Hakandahlstrom at English Wikipedia) | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) |

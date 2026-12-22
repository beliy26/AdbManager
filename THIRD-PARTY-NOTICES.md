# Сторонние компоненты

Projectivy Launcher (https://github.com/spocky/miproja1) и LTvLauncher (https://github.com/leanbitlab-org/LtvLauncher,
GPL-3.0) в приложение не входят: по запросу пользователя программа скачивает APK выбранного лаунчера
с GitHub Releases автора и устанавливает на устройство.

CleanYourTV Launcher 3.6 (MIT, данные о лицензиях в [репозитории ЧистыйТВ](https://github.com/by-sonic/chistytv/tree/android-v1.0.10/data/licenses/CleanYourTV)) скачивается из выпуска ЧистыйТВ по запросу пользователя.

LeanKey ([LeanKeyboard](https://github.com/yuliskov/LeanKeyboard), [MIT](https://github.com/yuliskov/LeanKeyboard/blob/master/LICENSE)) скачивается с GitHub Releases автора по запросу пользователя.
[Gboard](https://play.google.com/store/apps/details?id=com.google.android.inputmethod.latin) (Google LLC) устанавливается из APK, выбранного пользователем.
Установка клавиатур, возврат прежней клавиатуры и проверка сертификатов основаны на ЧистыйТВ 1.0.12
(коммит `3dca70b9bb31db70ce0706e8307e57c576144606`).

## ЧистыйТВ — база пакетов и правила защиты

Файл `Assets/Data/chistytv-packages.json` и список защищённых пакетов в `Services/PackageAdvisor.cs`
взяты из проекта [ЧистыйТВ](https://github.com/by-sonic/chistytv)
(коммит `622a03c8dbc96d3dfde324510f37e45ce277f625`). Источники данных базы перечислены в
[docs/SOURCES.md](https://github.com/by-sonic/chistytv/blob/main/docs/SOURCES.md) проекта.
Восстановление штатного главного экрана и исключение рекламных сервисов из поиска лаунчеров основаны на изменениях ЧистыйТВ 0.2.10–0.2.12.
Запись журнала до заморозки и сверка сертификатов по схемам подписи основаны на ЧистыйТВ 0.2.14
(коммит `28fea87d02e253e4b37b42f794ba1a8b3a97c4e4`).

```
MIT License

Copyright (c) 2026 by-sonic
Portions (PROMPT.md approach and package research) derived from CleanYourTV,
Copyright (c) 2026 Gathin, https://github.com/Gathin23/cleanyourtv, MIT License.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## CleanYourTV — списки отключения, защита Home и входов ТВ, аудит приватности

Файл `Assets/Data/cleanyourtv-packages.json` собран скриптом `tools/import-cleanyourtv.py` из списков
`examples/*/debloat.txt` проекта [CleanYourTV](https://github.com/Gathin23/cleanyourtv)
(коммит `2e51b2920d3c1162cdc1cbbcb760ff745a34e29a`). Оттуда же — правила защиты главного экрана, системных пакетов (`CORE_RE`) и
входов HDMI/AV (`tools/disable.sh`), проверка после обновления прошивки (`tools/check.py`) и каталог
пакетов аудита приватности (`tools/privacy.py`), переписанные на C#.

```
MIT License

Copyright (c) 2026 Gathin

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

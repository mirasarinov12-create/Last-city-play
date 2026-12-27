# LAST CITY

3D-игра про открытый город. Проект развивается в двух версиях:

| Версия | Где лежит | Состояние |
|---|---|---|
| **Браузерная** (Three.js) | `index.html` в корне | Сохраняется как есть, не трогаем. Сайт: https://mirasarinov12-create.github.io/Last-city-play/ |
| **Unity** (целевая) | [`unity/`](unity/) | Новая версия: Unity 6.3 LTS + URP, Android и Windows PC |

Цель — настоящая 3D-игра на Unity. Браузерная версия нужна только как источник
механик и как точка отсчёта.

---

## Unity-версия (главная)

- Папка проекта: [`unity/`](unity/)
- Как открыть и собрать: [`unity/README.md`](unity/README.md)
- **Точка входа для нового разработчика:** [`docs/UNITY-HANDOFF.md`](docs/UNITY-HANDOFF.md)
- Технический план: [`docs/UNITY-MIGRATION-PLAN.md`](docs/UNITY-MIGRATION-PLAN.md)
- Разбор механик (что переносим, что нет): [`docs/MECHANICS-MATRIX.md`](docs/MECHANICS-MATRIX.md)
- Отчёт о подготовке к запуску: [`docs/UNITY-REPORT.md`](docs/UNITY-REPORT.md)
- Что осталось сделать: [`docs/UNITY-TODO.md`](docs/UNITY-TODO.md)

Коротко: открыть `unity/` в Unity Hub (6.3 LTS), нажать Play — и попасть в
играбельный район: улицы, светофоры, дома, парк, машины, трафик, прохожие,
полиция, задания, магазин и смена времени суток. Камера переключается между
третьим и первым лицом (клавиша V).

**Честно:** прототип собран, но ещё ни разу не запускался в Unity —
в среде, где он писался, редактора не было. Первый шаг на стороне разработчика —
открыть проект и проверить компиляцию. Ни Play Mode, ни сборка Android/Windows
не выполнялись.

---

## Проверки

Браузерная версия (старая, не менялась):

```bash
node --test tests/*.test.mjs
```

Unity-версия (без компилятора Unity проверяем только синтаксис и ссылки):

```bash
node unity/Tools/check-csharp.js unity/Assets/LastCity
node unity/Tools/check-members.js unity/Assets/LastCity
node unity/Tools/generate-meta.js unity   # создать недостающие .meta
```

Те же проверки запускаются в GitHub Actions (`.github/workflows/unity-checks.yml`)
на каждом PR.

---

## Правила работы с проектом

1. `main` не меняется напрямую.
2. PR не объединяются без разрешения владельца.
3. Старые файлы не удаляются.
4. Новые ветки и PR публикуются только после согласования.

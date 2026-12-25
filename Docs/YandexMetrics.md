# Аналитика RunAwayGame

## Подключение

1. Для игры 443364 подключён [счётчик 115672651](https://metrika.yandex.ru/settings?id=115672651). Вебвизор и ограничение по адресам отключены. Номер задан в Assets/WebGLTemplates/RunAway/index.html. На localhost передача отключена.
2. [58 целей](https://metrika.yandex.ru/stat/conversion_rate?id=115672651) уже созданы. Для сверки `node Tests/metrica.cjs` выводит JSON со списком целей и шагами отчётов. Для создания недостающих JavaScript-целей через [Management API](https://yandex.ru/dev/metrika/ru/management/addgoal-example) запустить `node Tests/metrica.cjs --apply ID` с OAuth-токеном в переменной окружения METRICA_TOKEN только на рабочей машине. Не добавлять токен в игру или репозиторий. При совпадении имени с другой целью команда остановится. Отчёты сохраняются отдельно в интерфейсе Метрики.
3. В черновике открыть игру с параметром `_ym_debug=1`, проверить Reach goal с ID игры, затем проверить достижения целей в отчёте за сегодня. Проверить блокировщики, если нет запросов. Измерения до подключения счётчика не восстанавливаются.

## Отчёты и интерпретация

Восемь воронок сохранены с окном в один день и группировкой по типу устройства. Отчёты показывают последовательность действий игрока в этом окне, в том числе из разных попыток. Для анализа рекламы разделяйте события по placement. В общие показатели запросов и открытий входят также показы без награды.

| Участок | Шаги по порядку |
| --- | --- |
| [Старт](https://metrika.yandex.ru/stat/cc4d31e2-34bc-4459-8b33-561d6258efd6?id=115672651) | runStart → cp01 … cp09 |
| [Середина I](https://metrika.yandex.ru/stat/d52ca25c-a7bc-4c2b-95a7-02045f6dc4c2?id=115672651) | cp09 … cp18 |
| [Середина II](https://metrika.yandex.ru/stat/c0cf5541-c6da-4d9c-8950-775f30526e9f?id=115672651) | cp18 … cp27 |
| [Финиш](https://metrika.yandex.ru/stat/e148d156-235e-4aa4-a07a-40a5eabc0016?id=115672651) | cp27 … cp35 → runFinish |
| [За золото](https://metrika.yandex.ru/stat/c0843c5e-2eba-4e1d-ad66-d0403011b46f?id=115672651) | shopOpen → itemSelect → goldPurchase |
| [За Яны](https://metrika.yandex.ru/stat/8b688183-df18-4805-ab44-0c813acd660e?id=115672651) | shopOpen → bundleView → purchaseStart → purchaseSuccess |
| [За награду](https://metrika.yandex.ru/stat/eb8fc92b-6bae-4840-8ca9-032eb7903085?id=115672651) | adRequest → adOpen → adReward |
| [Закрытие рекламы](https://metrika.yandex.ru/stat/2704ab8d-1f23-499f-a586-86cd8ef3de59?id=115672651) | adRequest → adOpen → adClose |

Общие точки соединяют соседние участки. В каждый участок могут войти игроки с сохранением. Проценты четырёх отчётов нельзя перемножать для точной сквозной конверсии. Для неё создать отдельную воронку runStart → runFinish. Отвал между точками считать по пользователям соседних шагов одного отчёта. Нулевой знаменатель означает отсутствие данных.

Параметры сгруппированы по идентификатору события. События не содержат имён игроков, содержимого сохранений или платёжных токенов.

- runStart означает новый забег, runResume — загрузку прогресса. from и target обозначают границы участка. Финиш с кубком после cp35 имеет target 36. stageDeath показывает смерть до следующего этапа. deaths и stageMs показывают смерти и игровое время на участке с учётом повторных попыток. Для поиска сложных мест сопоставить потери с частотой смертей и пропусков. Бездействие тоже увеличивает время.
- cp01 … cp35 фиксируют взятую точку один раз за забег. method равен play или skip. При рекламном пропуске также приходит stageSkip. skipped равен 1 до конца забега после первого пропуска, resumed означает загруженное прохождение. achievementUnlock содержит ключ achievement.
- shopTab, gallerySelect, bundleView, bundleTry, bundleRent показывают вкладку, выбор на подиуме, подробности, примерку и аренду. item содержит ключ товара или раздела. coins у itemSelect и goldPurchase означает цену в золоте.
- adRequest, adOpen, adReward, adClose и adError разделены по placement. Для вознаграждений изучать finish, shop, rental, doubleGold и skip отдельно. replay — межстраничное объявление без вознаграждения. adReward фиксирует подтверждение SDK. Закрытие без награды не означает выдачу.
- purchaseSuccess требует подтверждения заказа или наличия товара после повторной сверки. purchaseIncomplete включает неподтверждённую оплату и ошибки. restoreResult отражает ручную проверку покупок. Для выручки использовать данные платежей платформы.

## Локальная проверка

Запустить `node Tests/premium.cjs` и `node Tests/premium-template.cjs`. Последний тест также принимает путь к собранному index.html. В Unity Editor перед Play Mode включить `UnityEditor.SessionState.SetBool("RunAway.TestMetrics", true)`. После теста вызвать `UnityEditor.SessionState.EraseBool("RunAway.TestMetrics")`.
# Regression baseline текущего прототипа

Проверено 2026-12-09 на Unity 7000.0.0a23. Матрица фиксирует фактические regression-инварианты существующего прототипа; это не подтверждение готовности новой Steam-симуляции из GDD 1.0.

| Область | Проверяемый инвариант | EditMode-покрытие |
| --- | --- | --- |
| Денежный долг и восстановление | Обязательные расходы при пустой кассе не превращают баланс в отрицательный; блокирующая работа может быть отменена, а rescue-контракт позволяет восстановить кассу и уменьшить долг. Длинное отсутствие ограничено одним разрешённым интервалом, один UTC timestamp не применяется повторно, откат часов не откатывает сохранённый timestamp. | `CompanySimulationTests.EmptyTreasuryCanCancelBlockedWorkAndRecoverWithoutQa`; `CompanySimulationTests.LongAbsenceConsumesItsWallClockTimestampOnlyOnce` |
| Выплаты и идемпотентность | Повторное принятие/обработка заказа не создаёт вторую выплату; QA блокирует выпуск до выполнения, а точная граница срока отличается от просрочки на одну секунду. Вознаграждение события выдаётся один раз. | `CompanySimulationTests.FirstOrderWaitsForQaThenPaysExactlyOnce`; `CompanySimulationTests.DeadlineCountsReleaseAtTheExactSecondAsOnTime`; `CampaignTests.TheSupportRetainerAddsWorkAndPaysOnlyOnce` |
| Периодические расчёты | На границе периода выпуск и подписка обрабатываются до зарплаты и аренды; при остановке и возобновлении поддержки подписка приостанавливается и позже возобновляется без дублирования периода. | `CompanySimulationTests.ReleaseAndSubscriptionPrecedePayrollAtThePeriodBoundary`; `CompanyOperationsTests.SupportCanResumeSubscriptionAfterTheBacklogFreezesIt` |
| Сетка офиса | Пересечение, выход за границы и заблокированный подход отклоняются без списания денег; поворот учитывает footprint; маршрут к столам остаётся проходимым, вход/подход и переезд проверяются. | `OfficePrototypeTests.GridRejectsOverlapsAndBlockedApproachesWithoutCharging`; `OfficePrototypeTests.AWallAcrossTheRoomCannotDisconnectReachableDesks`; `CompanyOperationsTests.AnnexRequiresMoneyAndReputationAndUsesTheDoorway` |
| Найм и назначения | Найм требует свободный стол и доступность кандидата; занятый стол нельзя переместить/продать до освобождения. Переназначение сотрудника не теряет незавершённую работу и не назначает его двум заказам одновременно; некорректная цель отклоняется. | `OfficePrototypeTests.HireNeedsAnEmptyDeskAndChargesTheListedSalary`; `OfficePrototypeTests.ManualOrderAssignmentPreservesWorkAndNeverDoubleBooksAnEmployee`; `CampaignTests.TheNextChapterUnlocksResearchAndSupportSpecialists` |
| Закреплённые версии модулей | Публикация новой версии не меняет закреплённую версию существующего клиента; переход клиента происходит только после завершения миграции. Сохранение/миграция схемы сохраняет pin версии. | `CompanyOperationsTests.StabilizationPublishesAfterQaAndMigrationLeavesExistingClientsPinnedUntilComplete`; `OfficePrototypeTests.ReusingAShippedCapabilityDiscountsItsShareAndCarriesDebt`; `CompanySaveTests.SchemaTwoPreservesExistingOfficeAndPinsVersionOne`; `CompanySaveTests.SchemaThreeKeepsP2OperationsAndHonorsExistingOffers` |

## Результат прогона

- Команда: `unity command test run --mode editor --filter-type Assembly --filter 'RD.Corporation.EditModeTests' --project-path 'C:\_DiskE\Projects\Unity\RD_Corporation' --format json`.
- Результат: **40/40 Passed**, 0 Failed; в Unity Console после прогона 0 ошибок, компиляция не провалена. В Console остаются 24 предупреждения.
- Новые тесты для T006 не понадобились: перечисленные текущие инварианты уже проверяются EditMode-набором. Все изменения этого этапа — документационные.

## Границы baseline и последующие проверки

- Это покрытие относится к существующему прототипу. В частности, часть тестов явно проверяет offline advancement; их нельзя считать контрактом Steam active-time, принятого в GDD 1.0. При реализации нового Core этот путь должен получить отдельные тесты, подтверждающие отсутствие начислений вне активной симуляции.
- Перед переносом финансового цикла добавить прямые проверки сверки `OpeningCash + receipts - payments = ClosingCash`, лимита/приоритета погашения долга с каждого поступления, неположительного баланса и идемпотентности периодического settlement.
- Новые сценарии для версионированных EngineVersion, save/load продукта и миграции с QA/rollback добавлять вместе с соответствующими Steam Core-правилами, не подменяя ими перечисленные baseline-тесты прототипа.
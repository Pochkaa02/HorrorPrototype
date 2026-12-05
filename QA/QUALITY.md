# Mother House · Проверки проекта

Проверки выполнены в Unity 6000.3.28f1 после импорта проекта в чистую папку.

| Набор | Пройдено | Ошибок | Пропущено |
| --- | ---: | ---: | ---: |
| Edit Mode | 45 из 45 | 0 | 0 |
| Play Mode | 7 из 7 | 0 | 0 |

Покрытие строк MotherHouse.Runtime составило **75,4 %**. Выполнено 4239 из 5621 строк. Полное покрытие не достигнуто. В отчёт включены все классы сборки. Без покрытия остались CleanupTrash, DeskShulker, EpisodeRuntimeProbe, HouseInteriorLayout, HouseInteriorPlacement, OccludedWorldLabel, PlatformCleanup.

Microsoft.Unity.Analyzers 1.28.0 обнаружил намеренную ошибку UNT0006 в контрольном файле. Других ошибок анализатор не нашёл.

[Машиночитаемый отчёт](quality-status.json) содержит результаты по каждому классу. Для повторного запуска используйте [инструкцию по проверке](../Documentation/Verification.md). Подробные логи, результаты NUnit и локальный отчёт о покрытии создаются в QA/Reports.

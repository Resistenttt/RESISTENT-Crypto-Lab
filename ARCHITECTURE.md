# RESISTENT Crypto Lab 1.0 • Архитектура

## Границы компонентов

| Область | Файл | Назначение |
|---|---|---|
| CORE, STORAGE | Core.cs | Типизированное состояние, замена JSON через временный файл, два отдельных канала stdout/stdin |
| CRYPTOGRAPHY, WALLET | wallet.mjs, studio.mjs | Однократная локальная генерация. Входом служат только тикер, длина и формат |
| BLOCKCHAIN | registry.mjs, network.mjs | Сетевые параметры, проверка адресов, адаптеры |
| NETWORK | network.mjs, bridge.mjs | HTTPS с фиксированными хостами, повторными запросами и защитой от ошибочного нуля |
| SECURITY | Core.cs, Window.cs, Assets.cs, bundle.cjs | Раздельные процессы, ограничение аргументов, скрытие фразы, проверка состава модулей |
| BENCHMARK, PROBABILITY | Engine.cs, Research.cs | Низкоприоритетные потоки, измерения, BigInteger, вероятность |
| MONITORING | Core.cs, Assets.cs | Явный список наблюдения, события, уведомления, экспорт |
| INTERFACE | Window.cs, Research.cs, Assets.cs | WPF, два языка, две темы, девять разделов |
| TESTING | verify.mjs, online.mjs, Checks.cs, Engine.cs, Window.cs | Контрольные векторы, сетевые и интеграционные тесты, режим QA |
| Поставка | Launcher.cs, pack.cmd | Один сжатый ресурс на EXE, установка в профиль либо временная распаковка |

В интерфейсе WPF отсутствуют веб-страницы. Криптографический процесс завершается после выдачи одной фразы и первого публичного адреса. У сетевого процесса нет импорта генератора. Бенчмарк работает внутри основного процесса без ссылок на сетевой модуль и выработки адресов.

## Сети и пути

| Сеть | Первый путь или семейство | Данные |
|---|---|---|
| BTC | m/44'/0'/0'/0/0, 49', 84' | Blockstream, mempool.space, до 15 подтверждённых операций |
| ETH | m/44'/60'/0'/0/0 | PublicNode, dRPC, Blockscout, Ethplorer, Routescan. ERC-20 либо отдельный USDC |
| BNB | m/44'/60'/0'/0/0 | PublicNode, BNB Chain, Binplorer, USDT |
| POL | m/44'/60'/0'/0/0 | PublicNode, dRPC, Polygon Blockscout, резервный запрос Routescan, USDC. История не подтверждена |
| SOL | m/44'/501'/0'/0' | Solana mainnet-beta, PublicNode. До 6 подписей, изменения SOL до 3, классические SPL |
| TRX | m/44'/195'/0'/0/0 | TronGrid getaccount и v1/accounts, до 15 операций, TRC-20 в базовых единицах |
| LTC | m/44'/2'/0'/0/0, 49', 84' | BlockCypher, Blockchair. До 30 ссылок на входы и выходы, группировка до 12 tx |
| DOGE | m/44'/3'/0'/0/0 | BlockCypher, Blockchair. P2PKH |

Базовые способы кодирования — Base58Check, SegWit Bech32, Ethereum EIP-55, TRON с байтом 0x41 и Solana Base58. При проверке допускается Bech32m, для EVM проверяется смешанный регистр. Публичный ключ SOL проверяется по длине после декодирования, допустимы адреса программ. У EVM-сетей выбран общий путь для совместимости. Для добавления адаптера расширяются реестр JS, соответствующая ветка inspect, перечень монет и элементы выбора в интерфейсе.

USD запрашивается у CoinGecko, резерв Coinbase. Кэш обычных запросов 20 с, цен 120 с, до 25 записей. Запросы последовательные. Ограничение между запросами к одному хосту 450 мс, BlockCypher 1250 мс, при HTTP 429 ожидание не менее 60 с. Нет гарантии непрерывного доступа без ключей. На отдельный HTTP-запрос отводится 10 с, общий предел ответа через IPC 90 с. Не все операции имеют независимый резерв. При сбое истории баланс может оставаться доступен.

## Расчёты

Space = 2^b точно. Для n независимых выборок с возвращением вероятность ≥1 совпадения с одной фиксированной фразой равна 1 − (1 − 2^−b)^n. Используется n / 2^b при b ≥ 128 и n ≤ 10^21. Относительная поправка второго порядка меньше 1,5 × 10^−18, прямое вычитание в double теряло бы точность. Целое n берётся округлением вниз частоты, умноженной на период. Значения скорости и цен оценочные. Для балансов используются целые BigInt и десятичные строки, для USD — double.

## Справочные материалы

- https://bips.dev/32/ , https://bips.dev/39/ , https://bips.dev/44/ , https://bips.dev/49/ , https://bips.dev/84/
- https://github.com/satoshilabs/slips/blob/master/slip-0010.md и slip-0044.md
- https://github.com/trezor/python-mnemonic/blob/master/vectors.json
- https://github.com/Blockstream/esplora/blob/master/API.md
- https://www.blockcypher.com/dev/bitcoin/
- https://developers.tron.network/reference/rate-limits
- https://solana.com/docs/rpc
- https://ethereum.org/developers/docs/apis/json-rpc/
- https://docs.bnbchain.org/bnb-smart-chain/developers/json_rpc/json-rpc-endpoint/
- https://docs.polygon.technology/pos/reference/rpc-endpoints/
- https://docs.blockscout.com/api-reference/get-address-transactions
- https://docs.coingecko.com/reference/simple-price

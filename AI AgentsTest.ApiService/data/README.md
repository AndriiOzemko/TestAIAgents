# Transaction Data Setup

Place your `transactions.csv` file in this directory.

Expected path: `AI AgentsTest.ApiService/data/transactions.csv`

The CSV should have the following columns:
- date (ISO timestamp)
- merchant
- amount (negative for expenses, positive for income)
- currency (USD)
- category
- account
- recurring (True/False)

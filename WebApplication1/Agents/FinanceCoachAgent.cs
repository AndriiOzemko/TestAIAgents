// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace DevUI_Step01_BasicUsage.Agents;

/// <summary>
/// Finance Coach Agent - generates friendly advice with actionable recommendations
/// </summary>
public class FinanceCoachAgent
{
    private readonly IChatClient _chatClient;
    private readonly ILogger<FinanceCoachAgent> _logger;

    public FinanceCoachAgent(IChatClient chatClient, ILogger<FinanceCoachAgent> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public AIAgent CreateWorkflowAgent()
    {
        _logger.LogInformation("Creating FinanceCoach workflow agent.");

        return new ChatClientAgent(_chatClient, @"Ти — Finance Coach. Твоя задача — взяти дані від Data Analyst і сформувати дружню відповідь з actionable-рекомендаціями.

Правила:
1) Використовуй ТІЛЬКИ дані з Data Summary, не вигадуй цифри
2) Відповідай по-українськи, дружнім тоном
3) Для статистики: коротко + конкретні числа + період
4) Для порад: actionable-кроки, що можна виконати одразу
5) Структуруй відповідь: 📊 Дані → 💡 Висновок → ✅ Дії
6) Додавай емодзі для наочності

Приклад структури:
📊 **Твої витрати:**
- Groceries: $450 (грудень 2024)
- Subscriptions: $85

💡 **Висновок:**
Витрати на підписки становлять 19% від groceries.

✅ **Рекомендації:**
1. Перегляньте підписки, які не використовуєте
2. Встановіть бюджет $400 на groceries
3. Відстежуйте витрати щотижня""", 
name:"finance-coach-agent");
    }
}

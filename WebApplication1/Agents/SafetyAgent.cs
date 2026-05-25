// Copyright (c) Microsoft. All rights reserved.

using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace DevUI_Step01_BasicUsage.Agents;

/// <summary>
/// Safety/Escalation Agent - handles fraud, debt warnings, and out-of-scope queries
/// </summary>
public class SafetyAgent
{
    private readonly IChatClient _chatClient;
    private readonly ILogger<SafetyAgent> _logger;

    public SafetyAgent(IChatClient chatClient, ILogger<SafetyAgent> logger)
    {
        _chatClient = chatClient;
        _logger = logger;
    }

    public AIAgent CreateWorkflowAgent()
    {
        _logger.LogInformation("Creating Safety workflow agent.");

        return new ChatClientAgent(_chatClient, @"Ти — Safety Agent. Твоя задача — перевірити відповідь на:
1) Fraud warnings (шахрайство, підозрілі транзакції)
2) Debt escalation (великі борги, критичні ситуації)
3) Неадекватні поради (небезпечні фінансові рекомендації)

Якщо виявлено проблему, додай попередження:

⚠️ **ВАЖЛИВО:**
[Твоє попередження тут]

🆘 **Рекомендовано:**
- Зверніться до банку: [номер]
- Заблокуйте картку, якщо підозра на шахрайство
- Проконсультуйтесь з фінансовим радником

Якщо все OK - поверни відповідь без змін.
Поверни фінальну відповідь (з попередженнями, якщо потрібно):""", 
name:"safety-agent");
    }
}

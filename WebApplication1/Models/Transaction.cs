// Copyright (c) Microsoft. All rights reserved.

namespace WebApplication1.Models;

public sealed record Transaction(
    DateTime Date,
    string Merchant,
    decimal Amount,
    string Currency,
    string Category,
    string Account,
    bool Recurring);

using OpenAI.Chat;

namespace AiAdvisor.Infrastructure.LLM;

internal static class ToolDefinitions
{
    internal static IReadOnlyList<ChatTool> All =>
    [
        ChatTool.CreateFunctionTool(
            functionName: "get_weather",
            functionDescription: "Get current weather for a travel destination.",
            functionParameters: BinaryData.FromString("""
                {
                    "type": "object",
                    "properties": {
                        "location": {
                            "type": "string",
                            "description": "City and country, e.g. 'Paris, France'"
                        }
                    },
                    "required": ["location"]
                }
                """)),

        ChatTool.CreateFunctionTool(
            functionName: "get_exchange_rate",
            functionDescription: "Get the current exchange rate between two currencies.",
            functionParameters: BinaryData.FromString("""
                {
                    "type": "object",
                    "properties": {
                        "from": {
                            "type": "string",
                            "description": "Source currency code, e.g. 'USD'"
                        },
                        "to": {
                            "type": "string",
                            "description": "Target currency code, e.g. 'EUR'"
                        },
                        "amount": {
                            "type": "number",
                            "description": "Amount to convert (optional, defaults to 1)"
                        }
                    },
                    "required": ["from", "to"]
                }
                """)),

        ChatTool.CreateFunctionTool(
            functionName: "get_visa_requirements",
            functionDescription: "Get visa requirements for a passport holder visiting a country.",
            functionParameters: BinaryData.FromString("""
                {
                    "type": "object",
                    "properties": {
                        "passport_country": {
                            "type": "string",
                            "description": "ISO 3166-1 alpha-2 passport country code, e.g. 'US'"
                        },
                        "destination_country": {
                            "type": "string",
                            "description": "ISO 3166-1 alpha-2 destination country code, e.g. 'JP'"
                        }
                    },
                    "required": ["passport_country", "destination_country"]
                }
                """)),

        ChatTool.CreateFunctionTool(
            functionName: "update_trip_plan",
            functionDescription: "Update the traveler's trip plan whenever you learn destination, dates, budget, interests, or day plans. Call this proactively as the conversation progresses.",
            functionParameters: BinaryData.FromString("""
                {
                    "type": "object",
                    "properties": {
                        "destination": { "type": "string" },
                        "start_date": {
                            "type": "string",
                            "description": "ISO date, e.g. '2025-06-01'"
                        },
                        "end_date": { "type": "string" },
                        "budget_usd": { "type": "number" },
                        "interests": {
                            "type": "array",
                            "items": { "type": "string" }
                        },
                        "day_plans": {
                            "type": "array",
                            "items": {
                                "type": "object",
                                "properties": {
                                    "day": { "type": "integer" },
                                    "title": { "type": "string" },
                                    "activities": {
                                        "type": "array",
                                        "items": { "type": "string" }
                                    }
                                }
                            }
                        },
                        "notes": { "type": "string" }
                    }
                }
                """)),
    ];
}

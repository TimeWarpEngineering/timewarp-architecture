#region Purpose
// JSON Schema of the UCP checkout session this host returns, served at UcpCheckoutAdapter.SchemaPath.
#endregion

#region Design
// A plain document, not a UCP entity schema: UCP authority binding ties dev.ucp.* schemas to
// ucp.dev, so the /.well-known/ucp profile names the ucp.dev schemas and never this URL. It is
// this host's narrower view of the same session (served here, so it always answers). It describes the fields UcpCheckoutAdapter writes: id, status, currency,
// line_items, totals, links, payment, messages, expires_at, and order on a completed session.
// The ucp-checkout tests read a session back and check it carries every required field here.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

internal static class UcpCheckoutSchema
{
  public const string Json = """
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "title": "UCP checkout session (TimeWarp.Architecture)",
  "type": "object",
  "required": ["ucp", "id", "status", "currency", "line_items", "totals", "links", "messages"],
  "properties": {
    "ucp": {
      "type": "object",
      "required": ["version", "capabilities", "payment_handlers"],
      "properties": {
        "version": { "type": "string" },
        "capabilities": { "type": "object" },
        "payment_handlers": { "type": "object", "minProperties": 1 },
        "status": { "type": "string" }
      }
    },
    "id": { "type": "string" },
    "status": { "enum": ["ready_for_complete", "complete_in_progress", "completed", "canceled"] },
    "currency": { "type": "string", "minLength": 3, "maxLength": 3 },
    "line_items": {
      "type": "array",
      "items": {
        "type": "object",
        "required": ["id", "item", "quantity", "totals"],
        "properties": {
          "id": { "type": "string" },
          "item": {
            "type": "object",
            "required": ["id", "title", "price"],
            "properties": {
              "id": { "type": "string" },
              "title": { "type": "string" },
              "price": { "type": "integer", "description": "Unit price in minor units." }
            }
          },
          "quantity": { "type": "integer", "minimum": 1 },
          "totals": { "$ref": "#/$defs/totals" }
        }
      }
    },
    "totals": { "$ref": "#/$defs/totals" },
    "links": {
      "type": "array",
      "items": {
        "type": "object",
        "required": ["type", "url"],
        "properties": { "type": { "type": "string" }, "url": { "type": "string", "format": "uri" } }
      }
    },
    "payment": { "type": "object" },
    "messages": { "type": "array" },
    "expires_at": { "type": "string", "format": "date-time" },
    "order": {
      "type": "object",
      "required": ["id", "permalink_url"],
      "properties": {
        "id": { "type": "string" },
        "permalink_url": { "type": "string", "format": "uri" },
        "payment_transaction": { "type": ["string", "null"] },
        "credits_granted": { "type": "number" }
      }
    }
  },
  "$defs": {
    "totals": {
      "type": "array",
      "items": {
        "type": "object",
        "required": ["type", "amount"],
        "properties": { "type": { "type": "string" }, "amount": { "type": "integer" } }
      }
    }
  }
}
""";
}

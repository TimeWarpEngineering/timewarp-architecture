ALTER TABLE feedback.feedback_items ALTER COLUMN "FeedbackStatus" DROP DEFAULT;
ALTER TABLE feedback.feedback_items ALTER COLUMN "LastActivityAt" DROP DEFAULT;
ALTER TABLE identity.credentials ALTER COLUMN "RegisteredAuthenticatorAttachment" DROP DEFAULT;
ALTER TABLE identity.site_settings ALTER COLUMN "AssistantName" DROP DEFAULT;

ALTER TABLE agent_links.agent_links RENAME CONSTRAINT "agent_links_Status_not_null" TO "agent_links_AgentHumanLinkStatus_not_null";
ALTER TABLE feedback.feedback_activity RENAME CONSTRAINT "feedback_activity_Kind_not_null" TO "feedback_activity_FeedbackActivityKind_not_null";
ALTER TABLE feedback.feedback_items RENAME CONSTRAINT "feedback_items_Kind_not_null" TO "feedback_items_FeedbackKind_not_null";
ALTER TABLE feedback.feedback_items RENAME CONSTRAINT "feedback_items_Severity_not_null" TO "feedback_items_FeedbackSeverity_not_null";
ALTER TABLE feedback.feedback_items RENAME CONSTRAINT "feedback_items_Status_not_null" TO "feedback_items_FeedbackStatus_not_null";
ALTER TABLE identity.credentials RENAME CONSTRAINT "credentials_RegisteredAttachment_not_null" TO "credentials_RegisteredAuthenticatorAttachment_not_null";
ALTER TABLE identity.credentials RENAME CONSTRAINT "credentials_Type_not_null" TO "credentials_CredentialType_not_null";
ALTER TABLE identity.principals RENAME CONSTRAINT "principals_Kind_not_null" TO "principals_PrincipalKind_not_null";
ALTER TABLE identity.site_settings RENAME CONSTRAINT "site_settings_EntraAcceptedTenantIds_not_null" TO "site_settings_EntraAcceptedTenants_not_null";
ALTER TABLE identity.site_settings RENAME CONSTRAINT "site_settings_XaiByokMode_not_null" TO "site_settings_AiByokMode_not_null";

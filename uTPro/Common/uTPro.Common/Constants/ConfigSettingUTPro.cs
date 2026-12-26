namespace uTPro.Common.Constants
{
    public struct ConfigSettingUTPro
    {
        public const string Key = "uTPro";
        public struct Backoffice
        {
            public const string Key = ConfigSettingUTPro.Key + ":Backoffice";
            public const string Enabled = Key + ":Enabled";
            public const string Domain = Key + ":Url";
        }

        public struct DomainPolicy
        {
            public const string Key = ConfigSettingUTPro.Key + ":DomainPolicy";
            public const string AllowedDomains = Key + ":AllowedDomains";
        }

        public struct ListRememberLanguage
        {
            public const string Key = ConfigSettingUTPro.Key + ":RememberLanguage";
            public const string Enabled = Key + ":Enabled";
            public struct ListExludeRequestLanguage
            {
                public const string Key = ListRememberLanguage.Key + ":ListExludeRequestLanguage";
                public const string Enabled = Key + ":Enabled";
                public const string Paths = Key + ":Paths";
            }
        }
    }
}

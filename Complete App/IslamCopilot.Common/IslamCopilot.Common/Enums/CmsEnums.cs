namespace IslamCopilot.Common.Enums;

/// <summary>Structural type of a CMS page section, driving the public renderer.</summary>
public enum SectionType
{
    Hero,
    FeatureGrid,
    Steps,
    Stats,
    RichText,
    ImageText,
    Cta,
    ChatPreview,
    Pricing,
    Footer
}

/// <summary>Publish lifecycle of a CMS-managed page. Public render only serves Published.</summary>
public enum SitePageStatus
{
    Draft,
    Published
}

/// <summary>Where a CMS page is served: public marketing (Landing) vs authenticated app shell.</summary>
public enum SiteAudience
{
    Public,
    App
}
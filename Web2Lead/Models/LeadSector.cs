namespace Web2Lead.Models
{
    /// <summary>
    /// Mirrors the int values of the customized Lead.industrycode picklist
    /// (CrmEarlyBound.Lead_IndustryCode: __1=1 בטחוני, __2=2 רשות מקומית, __3=3 אחר).
    /// </summary>
    public enum LeadSector
    {
        Security = 1,
        LocalAuthority = 2,
        Other = 3
    }
}

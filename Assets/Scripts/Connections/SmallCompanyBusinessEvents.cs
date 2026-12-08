using System;

namespace Uptime.Connections
{
    // Explicit Small content only; no topology inference, scaling or substitution of unavailable PURPOSEs.
    public static class SmallCompanyBusinessEvents
    {
        public static CompanyEventTypeDefinition[] Catalog(CompanyCircumstance c)=>c switch {
            CompanyCircumstance.ProductLaunch=>new[]{new CompanyEventTypeDefinition("promotional-email",false),new CompanyEventTypeDefinition("conversion-push",true)},
            CompanyCircumstance.FinancialAudit=>new[]{new CompanyEventTypeDefinition("sales-history-export",false),new CompanyEventTypeDefinition("inventory-verification",true)},
            CompanyCircumstance.AccidentalVirality=>new[]{new CompanyEventTypeDefinition("product-curiosity",true),new CompanyEventTypeDefinition("impulse-purchases",true)},
            _=>throw new ArgumentException("Unknown Small circumstance.") };
        public static string[] Pool(CompanyCircumstance c)=>Array.ConvertAll(Catalog(c),entry=>entry.Id);
        public static string[] Opening(CompanyCircumstance c)=>c switch {
            CompanyCircumstance.ProductLaunch=>new[]{"promotional-email"},
            CompanyCircumstance.FinancialAudit=>new[]{"inventory-verification","sales-history-export"},
            CompanyCircumstance.AccidentalVirality=>new[]{"product-curiosity"},
            _=>throw new ArgumentException("Unknown Small circumstance.") };
        public static PromotionalEmailSettings PromotionSettings()=>new() {
            ambientCapMeanSeconds=45,capDurationSeconds=55,
            bursts=new[]{Burst("product-lookup",2,2,.5f),Irregular("product-lookup",1,18,38,.5f),Irregular("order-submit",1,32,50,.75f)} };
        public static CompanyEventPlan Build(string type,string instance,float start,Random arrivals,PromotionalEmailSettings promotion)
        {
            string message;float cap=45,duration=50;CompanyBurst[] groups;
            switch(type)
            {
                case "promotional-email":
                    if(promotion==null)throw new ArgumentException("Small promotion settings required.");
                    message=promotion.launchMessage;cap=promotion.ambientCapMeanSeconds;duration=promotion.capDurationSeconds;groups=promotion.bursts;break;
                case "conversion-push":
                    message="Marketing is pushing another checkout campaign. Keep orders moving.";
                    groups=new[]{Burst("cart-pricing",1,2,.5f),Irregular("order-submit",1,18,40,.75f)};break;
                case "sales-history-export":
                    message="Finance is exporting the sales history. All of it.";cap=60;duration=55;
                    groups=new[]{Burst("sales-export",1,2,1)};break;
                case "inventory-verification":
                    message="The auditors are checking inventory records again.";cap=60;duration=45;
                    groups=new[]{Irregular("inventory-sync",1,4,22,.85f)};break;
                case "product-curiosity":
                    message="Product lookups are surging again. Keep the catalog moving.";
                    groups=new[]{Burst("product-lookup",2,2,.05f),Irregular("product-lookup",2,18,44,.05f)};break;
                case "impulse-purchases":
                    message="Impulse purchases keep coming in. Please let them finish.";
                    groups=new[]{Burst("cart-pricing",1,2,.1f),Irregular("order-submit",1,20,42,.2f)};break;
                default:throw new ArgumentException("Event type is not in the Small catalog: "+type);
            }
            return CompanyBusinessEvents.Assemble(type,instance,start,arrivals,message,cap,duration,groups);
        }
        private static CompanyBurst Burst(string purpose,int count,float at,float chance)=>new(){purposeId=purpose,quantity=count,afterSeconds=at,importantChance=chance};
        private static CompanyBurst Irregular(string purpose,int count,float first,float last,float chance)=>new(){pattern=CompanyArrivalPattern.Irregular,purposeId=purpose,quantity=count,afterSeconds=first,untilSeconds=last,importantChance=chance};
    }
}

using System;
using System.Collections.Generic;

namespace Uptime.Connections
{
    public readonly struct CompanyEventTypeDefinition
    {
        public string Id { get; }
        public bool Repeatable { get; }
        public CompanyEventTypeDefinition(string id, bool repeatable)
        { Id = id; Repeatable = repeatable; }
    }

    // Authored event decisions, never workload scaling or a universal pressure formula.
    public static class CompanyBusinessEvents
    {
        public static string CircumstanceId(CompanyCircumstance c)=>c switch {
            CompanyCircumstance.ProductLaunch=>"product-launch",CompanyCircumstance.FinancialAudit=>"financial-audit",
            CompanyCircumstance.AccidentalVirality=>"accidental-virality",_=>throw new ArgumentException("A shift needs one concrete circumstance.") };
        public static string Briefing(CompanyCircumstance c)=>c switch {
            CompanyCircumstance.ProductLaunch=>"Big product launch today. Marketing's expecting a lot of traffic. Please don't make this embarrassing.",
            CompanyCircumstance.FinancialAudit=>"The auditors are here. Finance wants every transaction accounted for.",
            CompanyCircumstance.AccidentalVirality=>"Someone famous mentioned us. Nobody knows why. Keep the website alive.",_=>throw new ArgumentException("Unknown circumstance.") };
        public static CompanyEventTypeDefinition[] Catalog(CompanyCircumstance c,CompanyContentVariant variant=CompanyContentVariant.Advanced)=>variant switch {
            CompanyContentVariant.Small=>SmallCompanyBusinessEvents.Catalog(c),
            CompanyContentVariant.Advanced=>AdvancedCatalog(c),_=>throw new ArgumentException("Unknown content variant.") };
        public static string[] Pool(CompanyCircumstance c,CompanyContentVariant variant=CompanyContentVariant.Advanced)
            =>Array.ConvertAll(Catalog(c,variant),entry=>entry.Id);
        public static string[] Opening(CompanyCircumstance c,CompanyContentVariant variant=CompanyContentVariant.Advanced)=>variant switch {
            CompanyContentVariant.Small=>SmallCompanyBusinessEvents.Opening(c),
            CompanyContentVariant.Advanced=>c switch {
                CompanyCircumstance.ProductLaunch=>new[]{"advertising-campaign","promotional-email"},
                CompanyCircumstance.FinancialAudit=>new[]{"inventory-verification","sales-history-export"},
                CompanyCircumstance.AccidentalVirality=>new[]{"storefront-surge"},
                _=>throw new ArgumentException("Unknown circumstance.") },
            _=>throw new ArgumentException("Unknown content variant.") };
        private static CompanyEventTypeDefinition[] AdvancedCatalog(CompanyCircumstance c)=>c switch {
            CompanyCircumstance.ProductLaunch=>new[]{new CompanyEventTypeDefinition("promotional-email",false),new CompanyEventTypeDefinition("advertising-campaign",false),new CompanyEventTypeDefinition("conversion-push",true)},
            CompanyCircumstance.FinancialAudit=>new[]{new CompanyEventTypeDefinition("sales-history-export",false),new CompanyEventTypeDefinition("inventory-verification",true),new CompanyEventTypeDefinition("revenue-reconciliation",true)},
            CompanyCircumstance.AccidentalVirality=>new[]{new CompanyEventTypeDefinition("storefront-surge",true),new CompanyEventTypeDefinition("product-curiosity",true),new CompanyEventTypeDefinition("impulse-purchases",true)},
            _=>throw new ArgumentException("Unknown circumstance.") };
        public static CompanyEventPlan Build(string type,string instance,float start,Random arrivals,PromotionalEmailSettings promotion,CompanyContentVariant variant=CompanyContentVariant.Advanced)
        {
            if(variant==CompanyContentVariant.Small)return SmallCompanyBusinessEvents.Build(type,instance,start,arrivals,promotion);
            if(variant!=CompanyContentVariant.Advanced)throw new ArgumentException("Unknown content variant.");
            string message;float cap=60,duration=60;CompanyBurst[] groups;
            switch(type)
            {
                case "promotional-email":
                    if(promotion==null)throw new ArgumentException("Promotion settings required.");
                    message=promotion.launchMessage;cap=promotion.ambientCapMeanSeconds;duration=promotion.capDurationSeconds;groups=promotion.bursts;break;
                case "advertising-campaign":
                    message="Ads are live. Marketing would like to remind us that clicks cost money.";duration=50;
                    groups=new[]{Burst("storefront-page",2,2,.25f),Irregular("storefront-page",2,15,42,.25f),Irregular("product-lookup",2,20,48,.4f)};break;
                case "conversion-push":
                    message="Marketing is pushing another checkout campaign. Let's keep orders moving.";duration=55;
                    groups=new[]{Burst("order-submit",1,2,.75f),Irregular("order-submit",2,15,52,.75f),Irregular("cart-pricing",2,6,38,.5f)};break;
                case "sales-history-export":
                    message="Finance is exporting the sales history. All of it.";cap=90;duration=60;
                    groups=new[]{Burst("sales-export",1,2,1),Irregular("sales-export",2,16,55,1)};break;
                case "inventory-verification":
                    message="The auditors are checking inventory records again.";cap=90;duration=55;
                    groups=new[]{Burst("inventory-sync",1,2,.85f),Irregular("inventory-sync",3,12,50,.85f)};break;
                case "revenue-reconciliation":
                    message="The numbers don't match. Finance is pulling the reports again.";cap=90;duration=35;
                    groups=new[]{Burst("sales-export",1,2,1),Burst("sales-export",1,8,1)};break;
                case "storefront-surge":
                    message="Storefront traffic is still surging from all those links.";duration=55;
                    groups=new[]{Burst("storefront-page",3,1,.05f),Irregular("storefront-page",5,8,50,.05f)};break;
                case "product-curiosity":
                    message="Product lookups are surging again. Keep the catalog moving.";duration=50;
                    groups=new[]{Burst("product-lookup",2,2,.05f),Irregular("product-lookup",4,10,48,.05f)};break;
                case "impulse-purchases":
                    message="Impulse purchases keep coming in. Please let them finish.";duration=55;
                    groups=new[]{Burst("order-submit",1,2,.2f),Irregular("order-submit",2,15,50,.2f),Irregular("cart-pricing",2,5,38,.1f)};break;
                default:throw new ArgumentException("Unknown company event type: "+type);
            }
            return Assemble(type,instance,start,arrivals,message,cap,duration,groups);
        }
        internal static CompanyEventPlan Assemble(string type,string instance,float start,Random arrivals,string message,float cap,float duration,CompanyBurst[] groups)
        {
            var instructions=new List<CompanyEventInstruction> {
                new(){id="announcement",kind=CompanyInstructionKind.InstantMessage,message=message},
                new(){id="cap-demand",kind=CompanyInstructionKind.AcquireAmbientCap,capId="ambient",capMeanSeconds=cap} };
            CompanyArrivalPlanBuilder.Append(instructions,groups,0,arrivals);
            instructions.Add(new CompanyEventInstruction { id="release-demand",afterSeconds=duration,kind=CompanyInstructionKind.ReleaseAmbientCap,capId="ambient" });
            return new CompanyEventPlan(instance,type,start,instructions.ToArray());
        }
        private static CompanyBurst Burst(string purpose,int quantity,float at,float chance)=>new(){purposeId=purpose,quantity=quantity,afterSeconds=at,importantChance=chance};
        private static CompanyBurst Irregular(string purpose,int quantity,float first,float last,float chance)=>new(){pattern=CompanyArrivalPattern.Irregular,purposeId=purpose,quantity=quantity,afterSeconds=first,untilSeconds=last,importantChance=chance};
    }
}

using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class Session
    {
        partial void ClubAction23(Manager m,Order o,ref Answer answer);

        Answer SportAction23(Manager m,Order o,Player p)
        {
            int club=m.Club,k=o.Option;
            bool own=p!=null && p.Team==club;
            Answer invalid=Answer.No("Решение недоступно. Проверьте игрока, клуб и дату.");
            string reply;
            switch(o.Kind)
            {
                case "number":
                    if(!own || k<1 || k>99)return invalid;
                    reply=game.ChangeNumber(p,k);
                    return p.Jersey==k ? Answer.Yes(p.Name+" · № "+k) : Answer.No(reply);
                case "tactic":
                    if(!own || !game.SetOrder42(p,k,o.Arg))return invalid;
                    return Answer.Yes(p.Name+" · "+new[]{"Равные составы","Большинство","Меньшинство"}[k]+
                        " · "+(Tactic42.Find(p.Position,o.Arg)?.Title??"выбор тренера"));
                case "line":
                    bool defence=o.Role==1;
                    if(game.CurrentAgreement(defence)!=null)return Answer.No("Дождитесь следующего разговора со штабом.");
                    var issue=game.CheckDraft32(game.ClubSelection(),defence,k,o.Take);
                    return issue==null ? Answer.Yes(game.ProposeLine(defence,k,o.Take)) : Answer.No(issue);
                case "unline":
                    if(k<0 || k>1 || game.CurrentAgreement(k==1)?.Accepted!=true)return invalid;
                    return Answer.Yes(game.WithdrawLine(k==1));
                case "autoUnits":return Answer.Yes(game.Agree418(null));
                case "units":
                    var proposal=Career.Defaults418(game.Style);
                    int at=0;
                    for(int i=0;i<proposal.Length;i++)
                    {
                        var unit=proposal[i];
                        int flags=o.Arg[i]-'0';
                        unit.Alternate=(flags&1)!=0;
                        unit.TwoBack=i>=2 || (flags&2)!=0;
                        unit.Pins=(1<<unit.Ids.Length)-1;
                        Array.Copy(o.Take,at,unit.Ids,0,unit.Ids.Length);
                        at+=unit.Ids.Length;
                    }
                    var previous=game.Special418;
                    reply=game.Agree418(proposal);
                    return previous==game.Special418 ? Answer.No(reply) : Answer.Yes(reply);
                case "intensity":
                    var training=Projection.Visible23(game,club,o.Target);
                    if(training==null || training.Team!=club || k< -1 || k>3)return invalid;
                    return Answer.Yes(game.Prescribe418(training,k));
                case "friendly":
                    var ids=o.Take??Array.Empty<string>();
                    if(game.PendingFixtures || game.MatchesOn(game.Day).Any() || ids.Distinct().Count()!=ids.Length ||
                        ids.Any(id=>!game.Players.Any(x=>x.Team==club && x.Id==id && !x.Retired && x.ReturnDay<=game.Day)))
                        return invalid;
                    game.SaveFriendlyLineup(ids);
                    return Answer.Yes(ids.Length==0?"Протокол очищен.":"Учтено участников контрольного матча · "+ids.Length);
                case "psychology":
                    if(!own || p.Morale>=50 || game.Staff[club].LastSession==game.Day)return Answer.No("Нужен игрок с настроением ниже 50 и свободное время психолога.");
                    return Answer.Yes(game.Session(p));
                case "discuss":
                    if(!own)return invalid;
                    return Answer.Yes(game.DiscussLine(p));
                case "feedback":
                    if(!own || k<0 || k>2)return invalid;
                    var review=game.ReviewForm42(p);
                    if(review.Block!=null)return Answer.No(review.Block);
                    return Answer.Yes(game.DiscussForm42(p,(Feedback42)k));
                case "reply":
                    int index=-1;
                    for(int i=0;i<game.Inbox.Count;i++)
                        if(Projection.LetterKey23(game.Inbox[i],i)==o.Target){index=i;break;}
                    if(index<0)return invalid;
                    var mail=game.Inbox[index];
                    var options=Projection.Replies23(mail);
                    if(k<0 || k>=options.Length)return invalid;
                    reply=game.Respond(mail,options[k]);
                    if(String.IsNullOrEmpty(reply) || String.IsNullOrEmpty(mail.Resolution))return Answer.No(reply??"Обращение закрыто.");
                    mail.Seen=true;
                    return Answer.Yes(reply);
                case "mentor":
                    var mentor=game.Players.Find(x=>x.Id==o.Arg && x.Team==club && !x.Relief && !x.Retired && !x.InSystem);
                    if(!own || !game.CanMentor(mentor,p))return Answer.No("Проверьте возраст и занятость наставника и ученика.");
                    reply=game.LinkMentor(mentor,p);
                    return game.Mentoring.Any(x=>x.Club==club && x.Student==p.Id && x.Mentor==o.Arg)
                        ? Answer.Yes(reply) : Answer.No(reply);
                case "unmentor":
                    if(!own || !game.Mentoring.Any(x=>x.Club==club && x.Student==p.Id))return invalid;
                    return Answer.Yes(game.UnlinkMentor42(p.Id));
                case "watch":
                    if(p==null || o.Confirm && own || game.Watchlist.Contains(p.Id)==o.Confirm)return invalid;
                    game.ToggleInterest(p);
                    return Answer.Yes(p.Name+(o.Confirm?" · добавлен в список наблюдения":" · наблюдение снято"));
                case "list":
                    if(!own || game.Listed42(p)==o.Confirm)return invalid;
                    reply=game.ListForTrade42(p,o.Confirm);
                    return game.Listed42(p)==o.Confirm ? Answer.Yes(reply) : Answer.No(reply);
                case "down": case "rehab":
                    if(!own || p.LastFarmGame==game.Day || !game.FarmSlot(club,k))return invalid;
                    reply=game.SendDown(p,k,o.Kind=="rehab");
                    return game.Farm.Contains(p)?Answer.Yes(reply):Answer.No(reply);
                case "promote":
                    var call=game.Farm.Find(x=>x.Id==o.Target && x.Team==club && !x.Retired);
                    if(call==null)return invalid;
                    reply=game.Recall(call);
                    return game.Players.Contains(call)?Answer.Yes(reply):Answer.No(reply);
                case "graduate":
                    var child=game.Youth41.Find(x=>x.Id==o.Target && x.Team==club && !x.Retired);
                    if(child==null)return invalid;
                    reply=game.Graduate41(child);
                    return game.Farm.Contains(child)?Answer.Yes(reply):Answer.No(reply);
                case "claim":
                    var listed=game.Farm.Find(x=>x.Id==o.Target && x.Team!=club && x.WaiverUntil>game.Day);
                    if(listed==null || listed.Claims.Contains(club)==o.Confirm)return invalid;
                    reply=game.Claim(listed);
                    return listed.Claims.Contains(club)==o.Confirm ? Answer.Yes(reply):Answer.No(reply);
                case "draft":
                    if(game.DraftYear==game.SeasonYear || !game.ProspectClass().Any(x=>x.Id==o.Target))return invalid;
                    reply=game.PickRookie(o.Target);
                    return game.DraftPick==o.Target?Answer.Yes(reply):Answer.No(reply);
                case "release":
                    if(!own || !o.Confirm)return invalid;
                    var quote=game.ReleaseTerms42(p,o.Role==1,k);
                    if(quote.Issue!=null)return Answer.No(quote.Issue);
                    reply=game.Release42(quote);
                    if(p.Team==club)return Answer.No(reply);
                    if(game.NextStartingGoalie==p.Id)game.NextStartingGoalie=null;
                    return Answer.Yes(reply);
                case "sell":
                    if(!own || !o.Confirm || !Hockey.Teams.Contains(o.Seller) || game.Managed(o.Seller) ||
                        !game.Available42(p,club))return invalid;
                    var bid=game.BuyingPrice(p,o.Seller);
                    if(!bid.Available || bid.Value!=o.Fee)return Answer.No("Изменились условия покупки.");
                    reply=game.SellTo(p,o.Seller);
                    return p.Team==o.Seller?Answer.Yes(reply):Answer.No(reply);
                case "package":return OfferPackage23(m,o);
                case "counter":return Counter23(m,o);
                default:return null;
            }
        }
    }
}

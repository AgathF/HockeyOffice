using System;
using System.Linq;

namespace HockeyOffice
{
    internal sealed partial class Decision231
    {
        internal Answer CoachRoles()
        {
            return own && game.ReturnRolesToCoach231(p) ?
                Answer.Yes(p.Name+" · все тактические роли снова выбирает тренер.") :
                Answer.No("Нет назначенных ролей или игрок недоступен.");
        }

        internal Answer ReadAll()
        {
            return ClubAnswer231(game.SeenAll231(Actor));
        }

        internal Answer Number()
        {
            if(!own || k<1 || k>99)return invalid;
            var reply=game.ChangeNumber(p,k);
            return p.Jersey==k ? Answer.Yes(p.Name+" · № "+k) : Answer.No(reply);
        }

        internal Answer Tactic()
        {
            if(!own || !game.SetOrder42(p,k,o.Arg))return invalid;
            return Answer.Yes(p.Name+" · "+new[]{"Равные составы","Большинство","Меньшинство"}[k]+
                " · "+(Tactic42.Find(p.Position,o.Arg)?.Title??"выбор тренера"));
        }

        internal Answer Line()
        {
            bool defence=o.Role==1;
            if(game.CurrentAgreement(defence)!=null)return Answer.No("Дождитесь следующего разговора со штабом.");
            var issue=game.CheckDraft32(game.ClubSelection(),defence,k,o.Take);
            return issue==null ? Answer.Yes(game.ProposeLine(defence,k,o.Take)) : Answer.No(issue);
        }

        internal Answer Unline()
        {
            if(k<0 || k>1 || game.CurrentAgreement(k==1)?.Accepted!=true)return invalid;
            return Answer.Yes(game.WithdrawLine(k==1));
        }

        internal Answer AutoUnits()
        {
            return Answer.Yes(game.Agree418(null));
        }

        internal Answer Units()
        {
            var proposal=Career.Defaults418(game.Style);
            int at=0;
            for(int i=0;i<proposal.Length;i++)
            {
                var unit=proposal[i];
                int flags=o.Arg[i]-'0';
                unit.Alternate=(flags&1)!=0;
                unit.TwoBack=i>=2 || (flags&2)!=0;
                unit.Pins=0;
                for(int j=0;j<unit.Ids.Length;j++)
                    if(o.Ref23==null || o.Ref23[at+j]=='1')unit.Pins|=1<<j;
                Array.Copy(o.Take,at,unit.Ids,0,unit.Ids.Length);
                at+=unit.Ids.Length;
            }
            var previous=game.Special418;
            var reply=game.Agree418(proposal);
            return previous==game.Special418 ? Answer.No(reply) : Answer.Yes(reply);
        }

        internal Answer Intensity()
        {
            var training=Projection.Visible23(game,club,o.Target);
            if(training==null || training.Team!=club || k< -1 || k>3)return invalid;
            return Answer.Yes(game.Prescribe418(training,k));
        }

        internal Answer Friendly()
        {
            var ids=o.Take??Array.Empty<string>();
            if(game.PendingFixtures || game.Played24(club) || ids.Distinct().Count()!=ids.Length ||
                ids.Any(id=>!game.Players.Any(x=>x.Team==club && x.Id==id && !x.Retired && x.ReturnDay<=game.Day)))
                return invalid;
            game.SaveFriendlyLineup(ids);
            return Answer.Yes(ids.Length==0?"Протокол очищен.":"Учтено участников контрольного матча · "+ids.Length);
        }

        internal Answer Psychology()
        {
            if(!own || p.Morale>=50 || game.Staff[club].LastSession==game.Day)return Answer.No("Нужен игрок с настроением ниже 50 и свободное время психолога.");
            return Answer.Yes(game.Session(p));
        }

        internal Answer Discuss()
        {
            if(!own)return invalid;
            return Answer.Yes(game.DiscussLine(p));
        }

        internal Answer Feedback()
        {
            if(!own || k<0 || k>2)return invalid;
            var review=game.ReviewForm42(p);
            if(review.Block!=null)return Answer.No(review.Block);
            return Answer.Yes(game.DiscussForm42(p,(Feedback42)k));
        }

        internal Answer Reply()
        {
            int index=-1;
            for(int i=0;i<game.Inbox.Count;i++)
                if(Projection.LetterKey23(game.Inbox[i],i)==o.Target){index=i;break;}
            if(index<0)return invalid;
            var mail=game.Inbox[index];
            var options=Projection.Replies23(mail);
            if(k<0 || k>=options.Length)return invalid;
            if(Career.Replies232(mail).Length>0)
                return ClubAnswer231(game.Reply232(Actor,mail,options[k],true),options[k]=="Отстранить главного тренера");
            var reply=game.Respond(mail,options[k]);
            if(String.IsNullOrEmpty(reply) || String.IsNullOrEmpty(mail.Resolution))return Answer.No(reply??"Обращение закрыто.");
            mail.Seen=true;
            return Answer.Yes(reply);
        }

        internal Answer Mentor()
        {
            var mentor=game.Players.Find(x=>x.Id==o.Arg && x.Team==club && !x.Relief && !x.Retired && !x.InSystem);
            if(!own || !game.CanMentor(mentor,p))return Answer.No("Проверьте возраст и занятость наставника и ученика.");
            var reply=game.LinkMentor(mentor,p);
            return game.Mentoring.Any(x=>x.Club==club && x.Student==p.Id && x.Mentor==o.Arg)
                ? Answer.Yes(reply) : Answer.No(reply);
        }

        internal Answer Unmentor()
        {
            if(!own || !game.Mentoring.Any(x=>x.Club==club && x.Student==p.Id))return invalid;
            return Answer.Yes(game.UnlinkMentor42(p.Id));
        }

        internal Answer Watch()
        {
            if(game.Watchlist.Contains(o.Target)==o.Confirm)return invalid;
            // A manager may remove a stale entry after retirement or a transfer.
            if(!o.Confirm)
            {
                game.Watchlist.RemoveAll(id=>id==o.Target);
                return Answer.Yes("Наблюдение снято.");
            }
            var target=game.ScoutTarget36(o.Target);
            if(target==null || target.Team==club || target.Retired || target.Relief)return invalid;
            game.ToggleInterest(target);
            return Answer.Yes(target.Name+" · добавлен в список наблюдения");
        }

        internal Answer List()
        {
            if(!own || game.Listed42(p)==o.Confirm)return invalid;
            if(game.Ad87(p)!=null)return Answer.No("Откройте объявление для просмотра и снятия.");
            var reply=game.ListForTrade42(p,o.Confirm);
            return game.Listed42(p)==o.Confirm ? Answer.Yes(reply) : Answer.No(reply);
        }

        internal Answer Down()
        {

            if(!own || p.LastFarmGame==game.Day || !game.FarmSlot(club,k))return invalid;
            var reply=game.SendDown(p,k,o.Kind=="rehab");
            return game.Farm.Contains(p)?Answer.Yes(reply):Answer.No(reply);
        }

        internal Answer Promote()
        {
            var call=game.Farm.Find(x=>x.Id==o.Target && x.Team==club && !x.Retired);
            if(call==null)return invalid;
            var reply=game.Recall(call);
            return game.Players.Contains(call)?Answer.Yes(reply):Answer.No(reply);
        }

        internal Answer Graduate()
        {
            var child=game.Youth41.Find(x=>x.Id==o.Target && x.Team==club && !x.Retired);
            if(child==null)return invalid;
            var reply=game.Graduate41(child);
            return game.Farm.Contains(child)?Answer.Yes(reply):Answer.No(reply);
        }

        internal Answer Claim()
        {
            if(game.Lower7(club))
            {
                string error=game.SetClaim87(o.Target,club,o.Confirm);
                return error==null?Answer.Yes(o.Confirm?"ВХЛ · заявка подана.":"ВХЛ · заявка отозвана."):Answer.No(error);
            }
            var listed=game.Farm.Find(x=>x.Id==o.Target && x.Team!=club && x.WaiverUntil>game.Day);
            if(listed==null || listed.Claims.Contains(club)==o.Confirm)return invalid;
            var reply=game.Claim(listed);
            return listed.Claims.Contains(club)==o.Confirm ? Answer.Yes(reply):Answer.No(reply);
        }

        internal Answer Draft()
        {
            if(game.DraftYear==game.SeasonYear || !game.ProspectClass().Any(x=>x.Id==o.Target))return invalid;
            var reply=game.PickRookie(o.Target);
            if(game.DraftYear!=game.SeasonYear || game.DraftPick!=o.Target)return Answer.No(reply);
            if(o.Confirm)
            {
                var affiliate=game.Farms7().FirstOrDefault(x=>game.FarmSlot(club,x.Id));
                if(affiliate!=null)reply+="\r\n"+game.SendDown(game.FindPro(o.Target),affiliate.Id);
            }
            return Answer.Yes(reply);
        }

        internal Answer Release()
        {
            if(!own || !o.Confirm)return invalid;
            var quote=reviewed?.Release??ReleaseTerms(game,p,o.Role==1,k);
            if(quote.Player!=p || quote.Mutual!=(o.Role==1) || quote.Percent!=k || quote.Day!=game.Day)return invalid;
            if(quote.Issue!=null)return Answer.No(quote.Issue);
            var reply=game.Release42(quote);
            if(p.Team==club)return Answer.No(reply);
            if(game.NextStartingGoalie==p.Id)game.NextStartingGoalie=null;
            return Answer.Yes(reply);
        }

        internal Answer Sell()
        {
            if(!own || !o.Confirm)return invalid;
            var bid=SalePrice(game,p,o.Seller);
            if(!bid.Available || bid.Value!=o.Fee)return Answer.No("Изменились условия покупки.");
            if(game.Room!=null)return game.QueueDomestic42(new TransferRequest{Player=p.Id,Buyer=o.Seller,Seller=club,
                Fee=bid.Value,Until=game.Day},sale:true);
            var reply=game.SellTo(p,o.Seller);
            return p.Team==o.Seller?Answer.Yes(reply):Answer.No(reply);
        }

        internal Answer Offer()
        {
            if(p!=null && !game.Domestic82(club,p))return Answer.No(game.CanNegotiate85(p,club)??"Используйте международный рынок.");
            if(game.Desk73(club,o.Seller))return LeagueTrade();
            var reason=game.BuyingIssue(p,club,o.Seller,o.Amount,o.Years,o.Role,o.Fee,o.Bonus);
            if (reason!=null) return Answer.No(reason);
            if (game.Managed(o.Seller)) return people==null?invalid:people.Propose(p);
            if(p.Team>=0 && game.LeagueBids24.Any(x=>x.Buyer==club && x.Take.Any(a=>a.Id==p.Id)))
                return Answer.No("Уже есть согласованная заявка. Сначала отзовите её.");
            string reply=game.Offer(p,o.Amount,o.Years,o.Role,o.Fee,o.Bonus);
            return Answer.Yes(p.Name+" · "+reply);
        }

        internal Answer Withdraw()
        {
            if (p==null || !game.AgentOffers.Any(b=>b.Club==club && b.PlayerId==p.Id))
                return Answer.No("Действующей заявки нет.");
            return Answer.Yes(p.Name+" · "+game.Withdraw(p));
        }

        internal Answer Role()
        {
            if (p==null || p.Team!=club || p.Team!=o.Seller || !o.Confirm) return Answer.No("Подтвердите роль игрока своего клуба.");
            bool accepted;
            string decision=game.RoleAnswer42(p,o.Role,true,out accepted);
            return accepted ? Answer.Yes(decision) : Answer.No(decision);
        }

        internal Answer Renew()
        {
            var p=Projection.Visible23(game,club,o.Target);
            if (p==null || p.Team!=club || p.Team!=o.Seller || o.Role!=k)
                return Answer.No("Проверьте клуб, зарплату, повторное продление и будущий лимит.");
            var issue=game.RenewalIssue86(p,o.Years,o.Amount,k);
            if(issue!=null)return Answer.No(issue);
            return Answer.Yes(game.Renew41(p,o.Years,o.Amount,k));
        }

        internal Answer Goalie()
        {
            var selected=Projection.Visible23(game,club,o.Target);
            if (o.Target!=null && (selected==null || !(p!=null && p.Team==club || game.Loan24(selected,club)) || selected.Position!="Вратарь" || selected.ReturnDay>game.Day))
                return Answer.No("Выберите доступного вратаря своего клуба.");
            game.NextStartingGoalie=o.Target;
            return Answer.Yes("Вратарь на следующий матч — "+(p?.Name ?? "выбор тренера")+".");
        }

        internal Answer Focus()
        {
            var p=Projection.Visible23(game,club,o.Target);
            var v=p?.Profile31;
            if (v==null || p.Team!=club || game.ProfileSchema31!=3 || v.Schema!=3 ||
                game.SkillsVersion341!=o.Ref23 || v.Kind!=(p.Position=="Вратарь"?"G":"S"))
                return Answer.No("Выберите навык игрока своего клуба.");
            var skill=v.Keys.FirstOrDefault(d=>d.Key==o.Arg);
            if(skill==null && o.Arg!=Order.CoachFocus344)
                return Answer.No("Навык недоступен для этого амплуа. Обновите карточку игрока.");
            p.Focus31(skill?.Key);
            return Answer.Yes("Тренировки · "+p.Name+" · "+(skill?.Name??"решение штаба"));
        }

        internal Answer Style()
        {
            if (k<0 || k>=Hockey.Styles.Length) return Answer.No("Неизвестный стиль.");
            return Answer.Yes(game.AskStyle(k));
        }

        internal Answer Load()
        {
            if(k< -1 || k>=Career.Loads.Length) return Answer.No("Проверьте нагрузку.");
            game.PracticePlan[club]=k;
            return Answer.Yes("Нагрузка — "+(k<0?"решает тренер":Career.Loads[k])+".");
        }

        internal Answer Price()=>ClubAnswer231(game.Strategy232(Actor,k,true));

        internal Answer Help()
        {
            game.DelegateDepth=o.Confirm;
            return Answer.Yes("Помощь при комплектации "+(o.Confirm?"включена.":"выключена."));
        }

        internal Answer Scout()
        {
            if (k<0 || k>=ScoutProfile.Market.Length) return Answer.No("Выберите скаута.");
            var scout=ScoutProfile.Market[k];
            // The caller supplies only the specialist and the player. Terms, cost,
            // prior knowledge and queue position are recomputed under the world lock.
            string issue;
            switch(o.Kind)
            {
                case "hire":
                    issue=game.HireIssue36(scout);
                    return issue==null?Answer.Yes(game.Hire(scout)):Answer.No(issue);
                case "scoutRenew":
                    issue=game.RenewIssue36(scout);
                    return issue==null?Answer.Yes(game.Renew36(scout)):Answer.No(issue);
                case "scoutFire":
                    issue=game.FireIssue36(scout);
                    return issue==null?Answer.Yes(game.Fire36(scout)):Answer.No(issue);
                case "scout":case "scoutDeep":
                    var target=game.ScoutTarget36(o.Target);
                    if(target==null || target.Team==club || target.Retired || target.Relief)return invalid;
                    bool deep=o.Kind=="scoutDeep";
                    issue=game.AssignmentIssue(target,scout,deep);
                    return issue==null?Answer.Yes(game.Assign(target,scout,deep)):Answer.No(issue);
                default:return invalid;
            }
        }

        internal Answer ExpiredSwap()
        {
            if(k<0 || k>=game.Inbox.Count)return invalid;
            var letter=game.Inbox[k];
            if(Projection.LetterKey23(letter,k)!=o.Target || letter.Subject!="Предложение обмена" ||
                !String.IsNullOrEmpty(letter.Resolution))return invalid;
            string result=game.CounterTrade(letter,null,null,0);
            return String.IsNullOrEmpty(letter.Resolution)?Answer.No(result):Answer.Yes(result);
        }

        internal Answer Exchange()
        {
            if(k<0 || k>=game.Inbox.Count || Projection.LetterKey23(game.Inbox[k],k)!=o.Target)
                return Answer.No("Обновите список входящих.");
            var mail=game.Inbox[k];
            if(mail.Subject!="Предложение обмена" || !string.IsNullOrEmpty(mail.Resolution))
                return Answer.No("Предложение недоступно.");
            string result=game.Respond(mail,o.Confirm?"Принять обмен":"Отказаться");
            mail.Seen=true;
            return Answer.Yes(result);
        }

        internal Answer Read()
        {
            if(k<0 || k>=game.Inbox.Count || Projection.LetterKey23(game.Inbox[k],k)!=o.Target)
                return Answer.No("Обновите список входящих.");
            return ClubAnswer231(game.Seen232(Actor,game.Inbox[k],true));
        }
    }
}

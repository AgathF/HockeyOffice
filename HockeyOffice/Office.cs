using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace HockeyOffice
{
	internal partial class Office : Form, IMessageFilter
	{
		private sealed class AwardNotice : Form
		{
			protected override bool ShowWithoutActivation
			{
				get
				{
					return true;
				}
			}
		}

		private readonly Label staffRoles = new Label();

		private readonly Label benchPolicy = new Label();

		private string activeSave;

		private Career game;

		private readonly Func<int, string> savePath;

		private bool refreshing;

		private readonly Color ink = Color.FromArgb(26, 43, 61);

		private readonly Color blue = Color.FromArgb(28, 82, 118);

		private readonly ComboBox club = Choice(Hockey.Clubs);

		private readonly ComboBox style = Choice(Hockey.Styles);

		private readonly ComboBox role = Choice(Hockey.Roles);

		private readonly NumericUpDown wage = Number(1, 250);

		private readonly NumericUpDown years = Number(1, 4);

		private readonly NumericUpDown fee = Number(0, 1000);


		private readonly ListView players = new SortableTable();

		private readonly Label header = new Label();

		private readonly Label finances = new Label();

		private readonly Label card = new Label();

		private readonly Label staff = new Label();

		private readonly Label terms = new Label();

		private readonly TextBox reply = new TextBox();

		private readonly LinkLabel journal = new LinkLabel();

		private readonly LinkLabel letterBody = new LinkLabel();

		private readonly Button send = new Button();

		private readonly ComboBox mailCategory = Choice(new string[6] { "Все обращения", "Трансферы", "Запросы тренера", "Запросы игроков", "Сообщения игроков", "Службы клуба" });

		private readonly ListView roster = new SortableTable();

		private readonly ListView letters = new SortableTable();

		private readonly ComboBox positionFilter = Choice(new string[4] { "Все амплуа", "Нападающий", "Защитник", "Вратарь" });

		private readonly Label rosterCard = new Label();

		private readonly Label rosterNote = new Label();

		private readonly ComboBox newsDay = new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList
		};

		private readonly TabPage inbox = new TabPage("Входящие клуба");

		private readonly TabPage scouting = new TabPage("Скауты");

		private readonly TabPage tactics = new TabPage("Звенья");

		private readonly ListView lines = new SortableTable();

		private readonly Label lineReply = new Label();

		private readonly ComboBox response = new ComboBox
		{
			DropDownStyle = ComboBoxStyle.DropDownList,
			Visible = false
		};

		private readonly ListBox specialists = new ListBox();

		private Player scoutTarget;

		private readonly Label targetName = new Label();

		private readonly TabPage recruiting = new TabPage("Интересы и отчёты");

		private readonly ComboBox shortlistMode = Choice(new[] { "В интересах", "Готовые отчёты", "★ Избранные", "Изменения" });

		private readonly TextBox marketQuery = new TextBox
		{
			MaxLength = 80
		};

		private readonly TextBox nameFilter = new TextBox();

		private readonly ListView shortlist = new SortableTable();

		private readonly ListView assignments = new SortableTable();

		private readonly Label shortlistNote = new Label();

		private readonly Label activeTitle = new Label();

		private readonly TextBox reportBody = new TextBox
		{
			Multiline = true,
			ReadOnly = true,
			ScrollBars = ScrollBars.Vertical,
			BackColor = Color.White
		};

		private Button interest;

		private Button shortlistInterest;

		private Button shortlistAssign;

		private Button shortlistProfile;

		private readonly Label scoutDetails = new Label();

		private readonly Label taskDetails = new Label();

		private readonly Label scoutReply = new Label();

		private Button hire;

		private Button assign;

		private Button answer;

		private Button decline;

		private Button counter;

		private Button advanceDay;

		private int lastClub = -1;

		private int lastDay = -1;

		private readonly Panel viewport = new Panel
		{
			Dock = DockStyle.Fill,
			AutoScroll = true
		};

		private readonly Panel canvas = new Panel();

		private readonly ComboBox zoom = Choice(new string[4] { "85%", "100%", "125%", "150%" });

		private readonly Dictionary<Control, Rectangle> designBounds = new Dictionary<Control, Rectangle>();

		private readonly Dictionary<ColumnHeader, int> columnSizes = new Dictionary<ColumnHeader, int>();

		private Font normalFont;

		private Font sectionFont;

		private float lastScale;

		private bool layingOut;

		private readonly Func<int, string> previousSave;

		private readonly TabPage economyPage = new TabPage("Экономика")
		{
			BackColor = Color.White
		};

		private readonly Panel economyBody = new Panel
		{
			Dock = DockStyle.Fill
		};

		private readonly Label summary = new Label
		{
			Dock = DockStyle.Top,
			Height = 38,
			ForeColor = Color.White,
			BackColor = Color.FromArgb(22, 62, 85),
			TextAlign = ContentAlignment.MiddleLeft
		};

		private int section;

		private int selectedArena = -1;

		private int statementYear;

		private Career shownCareer;

		private readonly string[] views = new string[10] { "Карта арен", "Продажи", "Инфраструктура", "Финансы", "Переезды", "Стратегия", "Прогноз", "Болельщики и штаб", "Бюджет", "Коммерция" };

		private readonly Button[] sections = new Button[10];

		private readonly ComboBox marketPosition = Choice(new string[4] { "Все амплуа", "Защитник", "Нападающий", "Вратарь" });

		private readonly ComboBox marketStyle = Choice(new string[1] { "Любой стиль" }.Concat(Hockey.Styles).ToArray());

		private readonly ComboBox marketSkill = Choice(new string[1] { "Любая характеристика" });

		private readonly NumericUpDown minFit = Number(1, 100);

		private readonly NumericUpDown minSkill = Number(1, 100);

		private readonly NumericUpDown maxSkill = Number(1, 100);

		private readonly Label filterSummary = new Label();

		private bool settingFilters;

		private readonly TabPage matchTab = new TabPage("Матч-центр");

		private readonly ComboBox homeClub = Choice(Hockey.Clubs);

		private readonly ComboBox awayClub = Choice(Hockey.Clubs);

		private readonly ComboBox[] trialStyle = new ComboBox[2]
		{
			Choice(Hockey.Styles),
			Choice(Hockey.Styles)
		};

		private readonly ComboBox[] trialGoalie = new ComboBox[2]
		{
			Choice(new string[1] { "Выбор тренера" }),
			Choice(new string[1] { "Выбор тренера" })
		};

		private readonly Label[] profiles = new Label[2]
		{
			new Label(),
			new Label()
		};

		private readonly Label projection = new Label();

		private readonly Label matchContext = new Label();

		private readonly CheckBox homeAdvantage = new CheckBox
		{
			Text = "Домашний лёд",
			Checked = true
		};

		private bool changingPreview;

		private readonly Dictionary<float, Font> linkFonts = new Dictionary<float, Font>();

		private readonly Queue<int> notifications = new Queue<int>();

		private AwardNotice notice;

		private Career noticeOwner;

		private readonly Label nextFixture = new Label
		{
			AutoEllipsis = true,
			TextAlign = ContentAlignment.MiddleLeft
		};

		private Button decisions;

		private TabControl pages;

		private readonly List<TabPage> visits = new List<TabPage>();

		private int visit = -1;

		private bool jumping;

		private Button back;

		private Button forward;

		private Button scoutOffer;

		private Button shortOffer;

		private readonly HashSet<Button> hiddenPageButtons = new HashSet<Button>();

		private static readonly string[] MatchSpeeds = new string[4] { "×5", "×10", "×25", "×100" };

		private static readonly int[] MatchIntervals = new int[4] { 1000, 500, 200, 50 };

		private readonly PictureBox portrait = new PictureBox
		{
			SizeMode = PictureBoxSizeMode.Zoom
		};

		private readonly Label trainingInfo = new Label();

		private readonly ListView practiceList = new SortableTable();

		private ComboBox plan;

		private bool showingPlan;

		private MedalProfile medals;

		internal readonly List<Form> Desks = new List<Form>();

		private readonly Dictionary<Form, Action> sync = new Dictionary<Form, Action>();

		private bool closingDesks;

		private bool exitAfterDay;

		internal Form busyDesk;


		private ScoutProfile CurrentScout
		{
			get
			{
				return specialists.SelectedItem as ScoutProfile;
			}
		}

		private Player ShortlistPlayer
		{
			get
			{
				return SelectedFrom(shortlist);
			}
		}

		private Player Selected
		{
			get
			{
				if (players.SelectedItems.Count != 0)
				{
					return players.SelectedItems[0].Tag as Player;
				}
				return null;
			}
		}

		private ClubMessage SelectedLetter
		{
			get
			{
				if (letters.SelectedItems.Count != 0)
				{
					return (ClubMessage)letters.SelectedItems[0].Tag;
				}
				return null;
			}
		}

		private bool MeasureFilter
		{
			get
			{
				if (!(marketSkill.Text == "Рост, см"))
				{
					return marketSkill.Text == "Вес, кг";
				}
				return true;
			}
		}

		private void DescribeSelection()
		{
			Player player = SelectedFrom(lines);
			string text = ClubStaff.Approach(game.HeadProfile(game.Club)) + " В последние 10 минут распределение смен зависит от счёта.";
			if (player != null)
			{
				string text2 = text;
				text = text2 + "\r\n\r\n" + player.Name + " · " + lines.SelectedItems[0].SubItems[4].Text;
				if (player.Position == "Вратарь")
				{
					text = text + ". Учитываются три матча, качество бросков и вчерашняя нагрузка. Вклад формы " + game.RecentSelection(player, game.Club).ToString("+0.0;-0.0;0") + ".";
				}
				else
				{
					string text3 = text;
					text = text3 + ". Настроение " + player.Morale.ToString("F0") + "/100. Вклад трёх предыдущих матчей в оценку выбора: " + game.RecentSelection(player, game.Club).ToString("+0.0;-0.0;0") + ".";
				}
			}
			benchPolicy.Text = text;
		}

		private void ViewBrigades()
		{
			if (FocusDesk("Спецбригады · "+Hockey.Clubs[game.Club])) return;
			var editor=new BrigadeEditor418(game,normalFont??Font,action=>Change(action));
			editor.PlayerMenu42=(view,point,id)=>ShowActions42(view,point,id);
			editor.Tactical42=OpenTactics42;
			ShowDesk(editor,()=>{ if (!editor.SameRoster42(game)) editor.Close(); else editor.UpdateRoles42(); });
		}

		private void OpenPsychologist()
		{
			Player[] roster = (from p in game.Players
				where p.Team == game.Club
				orderby p.Morale, p.Name
				select p).ToArray();
			if (roster.Length == 0)
			{
				return;
			}
			Form form = new Form();
			form.Text = "Индивидуальная встреча с психологом";
			form.ClientSize = new Size(510, 170);
			form.Font = Font;
			form.StartPosition = FormStartPosition.CenterParent;
			Form form2 = form;
			ComboBox pick = Choice(roster.Select((Player p) => p.Name + "  ·  настроение " + p.Morale.ToString("F1") + "/100").ToArray());
			pick.SetBounds(12, 14, 480, 30);
			form2.Controls.Add(pick);
			Label note = new Label
			{
				Text = "Одна встреча за игровой день. Психолог помогает хоккеисту восстановить настроение до нейтральной отметки 50.",
				AutoSize = false
			};
			note.SetBounds(12, 54, 480, 64);
			form2.Controls.Add(note);
			Button button = new Button();
			button.Text = "Провести встречу";
			button.AutoSize = true;
			Button button2 = button;
			button2.SetBounds(12, 120, 195, 32);
			button2.Click += delegate
			{
				Player p = roster[pick.SelectedIndex];
				note.Text = Decide231(NewOrder231("psychology",p));
				pick.Items[pick.SelectedIndex] = p.Name + "  ·  настроение " + p.Morale.ToString("F1") + "/100";
			};
			form2.Controls.Add(button2);
			ShowDesk(form2,()=>{
                for(int i=0;i<roster.Length;i++)pick.Items[i]=roster[i].Name+"  ·  настроение "+roster[i].Morale.ToString("F1")+"/100";
                button2.Enabled=pick.SelectedIndex>=0 && game.Players.Contains(roster[pick.SelectedIndex]) && roster[pick.SelectedIndex].Team==game.Club;
            });
		}

		private void RenderBudget(ClubAccount b)
		{
			int team = game.Club;
			int num = Math.Max(530, economyBody.Width - 65);
			FlowLayoutPanel flowLayoutPanel = Column();
			economyBody.Controls.Add(flowLayoutPanel);
			Heading(flowLayoutPanel, "01    Сколько можно потратить");
            BudgetOverview21(flowLayoutPanel,team,num);
			int num3 = game.Payroll(team);
			var clubButton=new Button {Text="Мой клуб · управление и история",AutoSize=true};
			clubButton.Click+=(sender,args)=>OpenClub232("budget");
			if(game.Active65)
            {
                clubButton.Text="Мой клуб · поручения, транши и помощь";
                flowLayoutPanel.Controls.Add(Line(game.Headline65(team),num));
            }
            flowLayoutPanel.Controls.Add(clubButton);
            if(game.HasFundDesk16(team))
            {
                var fund=new Button{Text="Стабилизационный фонд КХЛ",AutoSize=true};
                fund.Click+=(sender,args)=>OpenClub232("fund");
                flowLayoutPanel.Controls.Add(fund);
            }
			flowLayoutPanel.Controls.Add(Line((game.Active65?"Среднее за месяц   •   по договорам ":"За месяц   •   стабильные поступления ") + Rubles(game.MonthlyGuaranteed(team)) + "   /   обязательные расходы ≈ " + Rubles(game.MonthlyFixed(team)) + "\r\nРезерв покрывает часть расходов и разницу между ними и гарантиями. Выручка от матчей, перелёты, стройки и новые сделки в расчёт не входят.", num));
			flowLayoutPanel.Controls.Add(Line(game.Funds86(team),num));
			Label label2 = Line(game.BudgetText41(team),num);
			if (game.Minimum41(team)>game.Limits41(team).Floor || num3>game.Cap73(team) || game.Forecast41(team).Low<0)
			{
				label2.ForeColor = Color.Firebrick;
			}
			flowLayoutPanel.Controls.Add(label2);
			Heading(flowLayoutPanel, "02    Цены на оставшиеся места");
			flowLayoutPanel.Controls.Add(Line("Базовый билет   " + ClubMoney86.Cash(team,b.Ticket) + "     •     Текущий режим   " + Career.PricePlans[b.PricePlan] + "     •     Оценка финансиста   " + game.FinanceSkill(team) + "/100", num));
			Choice(flowLayoutPanel, Career.PricePlans, b.PricePlan, "Сохранить режим", true,
				j=>Decision231.Local(game,NewOrder231("price",option:j)).Text);
			var home=game.HomeDates6(team).FirstOrDefault();
			Fixture next=home?.Item1;
			int stage=home?.Item2??1;
			if (next != null)
			{
				BoxOffice boxOffice = b.Orders.FirstOrDefault((BoxOffice x) => x.Day == next.Day);
				flowLayoutPanel.Controls.Add(Line(game.DateOf(next.Day) + "    " + Hockey.Clubs[team] + " — " + Hockey.Clubs[next.Away] + (Career.Derby(team, next.Away) ? "   •   дерби" : "") + "     Уже продано разовых билетов   " + ((boxOffice != null) ? boxOffice.Seats.Sum() : 0), num));
				ListView listView = new ListView();
				listView.View = View.Details;
				listView.FullRowSelect = true;
				listView.Height = Math.Max(147, Font.Height * 7 + 22);
				listView.Width = num;
				listView.HeaderStyle = ColumnHeaderStyle.Nonclickable;
				listView.HideSelection = false;
				ListView listView2 = listView;
				string[] array = new string[6] { "Режим", "Стандарт", "Зрителей", "Заполнение", "Билеты, "+ClubMoney86.Million(team), "Итог, "+ClubMoney86.Million(team) };
				foreach (string text in array)
				{
					listView2.Columns.Add(text, Math.Max(123, (text == "Режим") ? 210 : ((num - 224) / 5)));
				}
				for (int num5 = 0; num5 < Career.PricePlans.Length; num5++)
				{
					int num6 = game.MatchPrice(team, next.Away, next.Day, stage, num5);
					ClubEntry clubEntry = game.Preview6(team,next,stage,num6);
					ListViewItem listViewItem = new ListViewItem(new string[6]
					{
						Career.PricePlans[num5],
						ClubMoney86.Cash(team,num6),
						clubEntry.Crowd.ToString("N0"),
						((double)clubEntry.Crowd / (double)clubEntry.Capacity).ToString("P0"),
						ClubMoney86.M(team,clubEntry.Tickets),
						ClubMoney86.M(team,clubEntry.Net)
					});
					if (num5 == b.PricePlan)
					{
						listViewItem.BackColor = Color.FromArgb(211, 238, 235);
					}
					listView2.Items.Add(listViewItem);
				}
				flowLayoutPanel.Controls.Add(listView2);
				flowLayoutPanel.Controls.Add(Line("Прогноз на ближайший матч. Итог включает торговлю и рекламу за вычетом расходов матча и доли арены. Абонементы оплачены отдельно.", num));
			}
			else
			{
				flowLayoutPanel.Controls.Add(Line("Следующая домашняя игра пока не назначена. Режим можно выбрать заранее.", num));
			}
			flowLayoutPanel.Controls.Add(Line("Фиксированная цена берётся из «Продаж». В остальных режимах клуб пересчитывает цену каждой волны по спросу, дате, сопернику и темпу продаж. «Доход» выбирает максимальный расчётный итог среди пробных тарифов. Диапазон — от 75 до 150% базы с шагом округления 25 ₽ и ограничениями на продажу билетов. Проданные места сохраняют цену.", num));
			flowLayoutPanel.Controls.Add(Line(game.Active65?game.HelpText65(team):"Годовая поддержка   " + Rubles(game.AnnualSupport(team)+game.AdvanceDeduction7(team)) + "    •    Поправка правления   " + Rubles(b.SupportAdjustment) + "\r\nС 1 августа правление корректирует поддержку в пределах 25% базовой суммы по текущим расходам, доходам и запасу денег за вычетом долга.", num));
			Button button = new Button();
			button.Text = "Изменить базовые цены";
			button.AutoSize = true;
			Button button2 = button;
			button2.Click += delegate
			{
				section = 1;
                if(pages.SelectedTab==economyPage && (economyDirty14 || shownCareer!=game || rendered14!=section))RenderEconomy();
			};
			flowLayoutPanel.Controls.Add(button2);
		}

		private static void Heading(FlowLayoutPanel panel, string title)
		{
			Label label = Line(title, 405);
			label.ForeColor = Color.FromArgb(0, 98, 125);
			label.Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold);
			panel.Controls.Add(label);
		}

		private void Choice(FlowLayoutPanel rows, string[] items, int selected, string text, bool enabled, Func<int, string> apply)
		{
			FlowLayoutPanel flowLayoutPanel = Row();
			ComboBox options = new ComboBox
			{
				Width = 252,
				DropDownStyle = ComboBoxStyle.DropDownList,
				Enabled = enabled
			};
			options.Items.AddRange(items);
			options.SelectedIndex = Math.Max(0, selected);
			Button button = new Button();
			button.Text = text;
			button.AutoSize = true;
			button.Enabled = enabled;
			Button button2 = button;
			button2.Click += delegate
			{
				Change(() => apply(options.SelectedIndex));
			};
			flowLayoutPanel.Controls.Add(options);
			flowLayoutPanel.Controls.Add(button2);
			rows.Controls.Add(flowLayoutPanel);
		}

		private void RenderPlan(ClubAccount b)
		{
			int i = game.Club;
			ClubProfile clubProfile = Career.ProfileFor(i);
			TableLayoutPanel tableLayoutPanel = new TableLayoutPanel();
			tableLayoutPanel.Dock = DockStyle.Fill;
			tableLayoutPanel.ColumnCount = 2;
			tableLayoutPanel.RowCount = 1;
			tableLayoutPanel.AutoScroll = true;
			TableLayoutPanel tableLayoutPanel2 = tableLayoutPanel;
			tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
			tableLayoutPanel2.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
			tableLayoutPanel2.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
			FlowLayoutPanel flowLayoutPanel = Column();
			FlowLayoutPanel flowLayoutPanel2 = Column();
			tableLayoutPanel2.Controls.Add(flowLayoutPanel, 0, 0);
			tableLayoutPanel2.Controls.Add(flowLayoutPanel2, 1, 0);
			economyBody.Controls.Add(tableLayoutPanel2);
			int width = Math.Max(315, economyBody.Width / 2 - 58);
			Heading(flowLayoutPanel, "01    Цели и бюджет • " + Career.SeasonName(game.SeasonYear));
            if(Nhl82.Is(i))flowLayoutPanel.Controls.Add(ClubUi.Button("НХЛ · заявка и ведомость",OpenCap82,true));
            else flowLayoutPanel.Controls.Add(ClubUi.Button("Лицензирование и состав лиг",()=>OpenLicensing7(),true));
            if(game.World73)flowLayoutPanel.Controls.Add(ClubUi.Button("Статистика всех лиг",Overview24));
			flowLayoutPanel.Controls.Add(Line((TesterView21.Enabled?clubProfile.Source+"\r\n":"")+"Цель — топ-" + clubProfile.Target + " регулярки. Доверие " + b.Trust + (game.Active65?"/100.\r\nБазовые договоры   ":"/100.\r\nУчредители и регион   ") + Rubles(game.AnnualSupport(i)+game.AdvanceDeduction7(i)) + " в год\r\nИгроки   " + Rubles(game.AnnualWages(i)) + " в год • начислено к выплате " + Rubles(b.Accrued) + "\r\nАппарат клуба   " + Rubles(game.AnnualStaff(i)) + " в год\r\nБаза и обеспечение   " + Rubles(game.AnnualOperations(i)) + " в год\r\nСодержание   " + Rubles(game.MonthlyUpkeep(i)) + " в месяц", width));
			if (!string.IsNullOrEmpty(b.Review))
			{
				flowLayoutPanel.Controls.Add(Line(b.Review, width));
			}
			Heading(flowLayoutPanel, "02    Генеральный партнёр");
			CommerceLink6(flowLayoutPanel, "Предложения и продление", 3);
			flowLayoutPanel.Controls.Add(Line(game.Active65?game.Next65(i):"Все гарантии клуба · " + Rubles(game.PartnerMonth6(i)) + " в месяц.", width));
			Heading(flowLayoutPanel, "03    Ликвидность");
			flowLayoutPanel.Controls.Add(Line("Долг   " + Rubles(b.Debt) + " • " + b.DebtMonths + " мес. до погашения. Дней в минусе   " + b.RedDays + (game.Active65?". Без процентов на дефицит.":". Овердрафт 1,8% в месяц.")+" Кредит на 24 месяца под 1% в месяц, основной долг по " + Rubles(game.Principal7(i)) + (game.Active65?" за месяц. Кредит выдаётся один раз за карьеру клуба.":" за месяц."), width));
			Button button = new Button();
			button.AutoSize = true;
			button.Text = "Взять кредит " + Rubles(Career.Loan232);
			button.Enabled = game.Borrow232(game.Local232(),false).Ok;
			Button button2 = button;
			button2.Click += delegate
			{
                Desk14.Ask(this,"Кредит","Оформить кредит на 24 месяца?",
                    ()=>Decide231(Order.ClubLocal231(game,"budget/loan")),()=>game.Borrow232(game.Local232(),false).Ok);
			};
			flowLayoutPanel.Controls.Add(button2);
			Heading(flowLayoutPanel2, "04    Права на арену");
			flowLayoutPanel2.Controls.Add(Line((TesterView21.Enabled?game.Origin63(i)+"\r\n":"") + game.Terms63(i) + ". " + ((i == 0 && game.Shared63(i)) ? "Доходы от матчей «Драконов» за вычетом расходов получает оператор." : "Условия на сезон можно выбрать по 25 августа включительно."), width));
			if (game.Rights63(i) > 0)
			{
				for (int num = 0; num < 3; num++)
				{
					if (game.CanLease(i) || b.Lease == num)
					{
						flowLayoutPanel2.Controls.Add(Line(num + 1 + ". " + Career.LeasePlans[num] + " • " + Rubles(game.MatchRent(i, num)) + " за матч + " + game.Share(i, num) + "% надбавки премиум, маржи питания и парковки.", width));
					}
				}
				if (game.CanLease(i))
				{
					Choice(flowLayoutPanel2, Career.LeasePlans, b.Lease, "Закрепить", true, (int option) => Decision231.ClubLocal(game,"venue/rent",option));
				}
			}
			Heading(flowLayoutPanel2, "05    Предсезонка • 8–21 августа");
			for (int num2 = 0; num2 < 3; num2++)
			{
				flowLayoutPanel2.Controls.Add(Line(Career.Camps[num2] + "   " + Rubles(game.CampCost(i, num2)) + " • прогресс тренировок +" + num2 * 12 + "% • восстановление +" + ((double)num2 * 0.8).ToString("F1"), width));
			}
			Choice(flowLayoutPanel2, Career.Camps, b.CampMode, "Выбрать", b.CampYear != game.SeasonYear, campMode=>Decision231.ClubLocal(game,"budget/camp",campMode));
			Heading(flowLayoutPanel2, "06    Переезды и ночёвки");
			flowLayoutPanel2.Controls.Add(Line("Экономичный рейс дешевле на 21%, дорожная усталость выше на 25%. Прямой дороже на 24%, усталость ниже на 22%. Уровень гостиниц также меняется. На коротких маршрутах команда едет автобусом.", width));
			Choice(flowLayoutPanel2, Career.TransportOptions, b.Transport, "Выбрать", true, transport=>Decision231.ClubLocal(game,"budget/ride",transport));
		}

		private void RenderForecast(ClubAccount b)
		{
			FlowLayoutPanel flowLayoutPanel = Column();
			economyBody.Controls.Add(flowLayoutPanel);
			int i = game.Club;
			Heading(flowLayoutPanel, "План на 30 дней • с " + game.DateOf(game.Day + 1));
			flowLayoutPanel.Controls.Add(Line("Расчёт при текущих ценах, составе и маршруте. Учитываются запланированные матчи регулярки. Сравните сценарии для следующих домашних игр. В прогноз не входят новые сделки, будущие серии плей-офф, выплаты лиги и концерты."));
			ListView listView = FinanceList(new string[4] { "Статья", "Базовый", "Слабый спрос", "Высокий спрос" }, new int[4] { 310, 155, 155, 155 });
			listView.Dock = DockStyle.None;
			listView.Width = 805;
			listView.Height = 330;
			long[][] array = game.Forecast232(game.Local232());
			string[] array2 = Career.ForecastLabels232;
			int j;
			for (j = 0; j < array2.Length; j++)
			{
				ListViewItem listViewItem = new ListViewItem(new string[1] { array2[j] }.Concat(array.Select((long[] r) => Rubles(r[j]))).ToArray());
				if (j == array2.Length - 1)
				{
					listViewItem.BackColor = ((array[0][j] < 0) ? Color.MistyRose : Color.LightCyan);
				}
				listView.Items.Add(listViewItem);
			}
			flowLayoutPanel.Controls.Add(listView);
			flowLayoutPanel.Controls.Add(Line("План по последним шести играм или нормативу арены. Абонементы по спросу и выбранной скидке. Сценарии −20% и +15%. Новые цены в плане не учитываются. Горизонт ограничен 31 июля."));
			Heading(flowLayoutPanel,"Состав и деньги на три сезона");
            foreach(var season in game.SnapshotFor62(i).Horizon)flowLayoutPanel.Controls.Add(Line(game.SeasonPlan86(i,season)));
            if(Nhl82.Is(i)){
                Heading(flowLayoutPanel,"Заявка НХЛ");
                flowLayoutPanel.Controls.Add(Line(game.CapView82(i).Summary));
                flowLayoutPanel.Controls.Add(ClubUi.Button("Регистрация и ведомость USD",OpenCap82,true));return;
            }
            Heading(flowLayoutPanel, "Зарплаты игроков");
			ListView listView2 = FinanceList(new string[4] { "Хоккеист", "Зарплата", "За счёт клуба", "В потолке¹" }, new int[4] { 264, 151, 186, 153 });
			listView2.Dock = DockStyle.None;
			listView2.Width = 805;
			listView2.Height = 295;
			foreach (var item in game.Payroll232(game.Local232()))
			{
				var payRow=new ListViewItem(new string[4]
				{
					item.Name,
					Career.Amount41(item.Guarantee) + " млн ₽",
					Career.Amount41(item.ClubShare) + " млн ₽",
					Career.Amount41(item.Cap) + " млн ₽"
				}) { Tag=game.FindPro(item.Id) };
                listView2.Items.Add(payRow);
			}
            BindPlayerActions42(listView2);
            var limits=game.Limits41(i);
			listView2.Items.Add(new ListViewItem(new[]{ "Льгота за мероприятия", "—","—","−"+Career.Amount41(Math.Min(50000000,limits.EligibleAd))+" млн ₽" }));
			flowLayoutPanel.Controls.Add(listView2);
			flowLayoutPanel.Controls.Add(Line("¹ До общей льготы. Накладные расходы клуба 14%. Расчётный лимит льготы за мероприятия 50 млн ₽ на клуб. Без подтверждения льгота не применяется."));
			flowLayoutPanel.Controls.Add(Line(game.BudgetText41(i)));
		}

		private string SlotDirectory(int team)
		{
			string path = savePath(team);
			return Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "-careers");
		}

		private string NewSlot(int team, bool snapshot)
		{
			return Path.Combine(SlotDirectory(team), (snapshot ? "save-" : "auto-") + Guid.NewGuid().ToString("N") + ".xml");
		}

		private IEnumerable<string> Slots(int team, bool includeSnapshots)
		{
			string path = savePath(team);
			if (File.Exists(path))
			{
				yield return path;
			}
			string dir = SlotDirectory(team);
			if (!Directory.Exists(dir))
			{
				yield break;
			}
			try
			{
				string[] files = Directory.GetFiles(dir, includeSnapshots ? "*.xml" : "auto-*.xml");
				for (int i = 0; i < files.Length; i++)
				{
					yield return files[i];
				}
			}
			finally
			{
			}
		}

		private string Latest(int team)
		{
			return Slots(team, false).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
		}

		private static string SlotName(Career c)
		{
			if (!string.IsNullOrWhiteSpace(c.CareerName))
			{
				return c.CareerName;
			}
			return Hockey.Clubs[c.Club] + " · сезон " + Career.SeasonName(c.SeasonYear);
		}

		private void Activate(Career next, string path)
		{
			career14++;
            edits14.Clear();
			CloseDesks();
			game = next;
			BindPositionViewer();
			activeSave = path;
			refreshing = true;
			club.SelectedIndex = game.Club;
			lastClub = (lastDay = -1);
			refreshing = false;
			homeClub.SelectedIndex = game.Club;
			awayClub.SelectedIndex = Hockey.DefaultOpponent(game.Club);
			ResetVisits();
			ScaleWorkspace();
			RefreshAll(null);
			Defaults();
			Details();
			Text = game.OfficeTitle11+"   /   "+SlotName(game);
		}

		internal void StartCareer(int team, string name, bool dynamicLeagues=false)
		{
			Career career = Career.NewOffice31(team,solo73:true);
			career.Enable7(dynamicLeagues);
			career.CareerName = (string.IsNullOrWhiteSpace(name) ? (Hockey.Clubs[team] + " · новая карьера") : name.Trim());
			Saves.Write(game, activeSave);
			string path = NewSlot(team, false);
			Saves.Write(career, path);
			Activate(career, path);
		}

		internal string SaveSnapshot(string label)
		{
			string text = NewSlot(game.Club, true);
			game.SaveLabel = (string.IsNullOrWhiteSpace(label) ? (SlotName(game) + " · " + game.DateOf(game.Day)) : label.Trim());
			try
			{
				Saves.Write(game, text);
				return text;
			}
			finally
			{
				game.SaveLabel = null;
			}
		}

		internal void ResumeSlot(string source, bool isAuto)
		{
			if (!string.Equals(source, activeSave, StringComparison.OrdinalIgnoreCase))
			{
				Career career = Saves.Read(source);
				if (career.Club < 0 || !career.Offices7.Contains(career.Club))
				{
					throw new InvalidDataException("Неизвестный клуб в сохранении.");
				}
				if (!isAuto && !string.IsNullOrWhiteSpace(career.SaveLabel))
				{
					career.CareerName = career.SaveLabel;
				}
                bool rewrite=!isAuto || career.SaveLabel!=null || career.Storage21==0 ||
                    career.PreviousSlot31!=null || career.OldFile9!=null || career.BackupBeforeCompact!=null;
				career.SaveLabel = null;
				string path = (isAuto ? source : NewSlot(career.Club, false));
				Saves.Write(game, activeSave);
				if(rewrite)Saves.Write(career, path);
                else
                {
                    // Latest() uses file times, including when both slots belong
                    // to the same club. Preserve selection without rewriting data.
                    var outgoing=File.GetLastWriteTimeUtc(activeSave);
                    var now=DateTime.UtcNow;
                    File.SetLastWriteTimeUtc(path,now>outgoing?now:outgoing.AddTicks(1));
                }
				Activate(career, path);
			}
		}

		private bool IsSaveFile(string path)
		{
			if (string.IsNullOrEmpty(path) || !File.Exists(path))
			{
				return false;
			}
			Func<string, bool> same = (string f) => f != null && string.Equals(Path.GetFullPath(f), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);
			if (Registry7.Opening.Concat(Registry7.Lower).Concat(Nhl82.Teams).Any((int t) => same(savePath(t))) || (previousSave != null && Enumerable.Range(0, 2).Any((int t) => same(previousSave(t)))))
			{
				return true;
			}
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
			Guid result;
			if (Path.GetExtension(path).Equals(".xml", StringComparison.OrdinalIgnoreCase) && (fileNameWithoutExtension.StartsWith("auto-", StringComparison.Ordinal) || fileNameWithoutExtension.StartsWith("save-", StringComparison.Ordinal)) && Guid.TryParseExact(fileNameWithoutExtension.Substring(5), "N", out result))
			{
				return Registry7.Opening.Concat(Registry7.Lower).Concat(Nhl82.Teams).Any((int t) => same(Path.Combine(SlotDirectory(t), Path.GetFileName(path))) && (File.GetAttributes(SlotDirectory(t)) & FileAttributes.ReparsePoint) == 0);
			}
			return false;
		}

		internal bool DeleteSlot(string path, DateTime listed, Func<string, bool> confirm)
		{
			if (busyDesk != null)
			{
				throw new InvalidOperationException("Сначала завершите текущую игровую операцию.");
			}
			if (!IsSaveFile(path) || File.GetLastWriteTimeUtc(path) != listed)
			{
				throw new IOException("Сохранение изменилось или недоступно. Обновите список.");
			}
			bool flag = string.Equals(Path.GetFullPath(path), Path.GetFullPath(activeSave), StringComparison.OrdinalIgnoreCase);
			string path2 = null;
			Career career = null;
			string arg = "Остальные сохранения останутся на месте.";
			if (flag)
			{
				foreach (string item in (from f in Slots(game.Club, false)
					where !string.Equals(f, path, StringComparison.OrdinalIgnoreCase) && IsSaveFile(f)
					select f).OrderByDescending(File.GetLastWriteTimeUtc))
				{
					try
					{
						Career career2 = Saves.Read(item);
						if (career2.Club == game.Club)
						{
							career = career2;
							path2 = item;
							break;
						}
					}
					catch (InvalidOperationException)
					{
					}
					catch (InvalidDataException) { }
                    catch (IOException)
					{
					}
					catch (UnauthorizedAccessException)
					{
					}
				}
				arg = "Открытая карьера закроется. " + ((career == null) ? "Начнётся новая игра за тот же клуб." : ("Откроется «" + SlotName(career) + "» от " + career.DateOf(career.Day) + "."));
			}
			if (!confirm(arg))
			{
				return false;
			}
			if (flag && career == null)
			{
				career = Career.NewOffice31(game.Club,solo73:true);
				path2 = NewSlot(game.Club, false);
			}
			if (!IsSaveFile(path) || File.GetLastWriteTimeUtc(path) != listed)
			{
				throw new IOException("Файл изменился. Удаление отменено.");
			}
			File.Delete(path);
			if (flag)
			{
				Activate(career, path2);
			}
			return true;
		}

		private void OpenCareerMenu()
		{
			if (FocusDesk("Карьеры и сохранения"))
			{
				return;
			}
			Form dialog = new Form
			{
				Text = "Карьеры и сохранения",
				ClientSize = new Size(885, 500),
				MinimumSize = new Size(610, 390),
				StartPosition = FormStartPosition.CenterParent,
				Font = new Font("Segoe UI", 10f)
			};
			SortableTable list = new SortableTable
			{
				Dock = DockStyle.Fill
			};
			SetupTable(list);
			list.Columns.Add("Название", 260);
			list.Columns.Add("Клуб", 130);
			list.Columns.Add("Игровая дата", 115);
			list.Columns.Add("Тип", 135);
			list.Columns.Add("Записано", 114);
			Label current = new Label
			{
				Dock = DockStyle.Top,
				Height = 67,
				Padding = new Padding(9)
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Bottom;
			flowLayoutPanel.Height = 185;
			flowLayoutPanel.AutoScroll = true;
			flowLayoutPanel.Padding = new Padding(6);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			TextBox title = new TextBox
			{
				Width = 215,
				MaxLength = 70
			};
			ComboBox team = Choice(Hockey.Clubs);
			team.SelectedIndex = game.Club;
			Button load = new Button
			{
				Text = "Загрузить выбранное",
				AutoSize = true
			};
			Button button = new Button();
			button.Text = "Сохранить игру";
			button.AutoSize = true;
			Button button2 = button;
			Button copy = new Button
			{
				Text = "Создать копию",
				AutoSize = true
			};
			Button button3 = new Button();
			button3.Text = "Новая карьера · выбрать лигу";
			button3.AutoSize = true;
			Button button4 = button3;
			flowLayoutPanel2.Controls.Add(new Label
			{
				Text = "Название",
				AutoSize = true,
				Margin = new Padding(3, 7, 3, 3)
			});
			flowLayoutPanel2.Controls.Add(title);
			flowLayoutPanel2.Controls.Add(button2);
			flowLayoutPanel2.Controls.Add(copy);
			flowLayoutPanel2.Controls.Add(load);
			flowLayoutPanel2.SetFlowBreak(load, true);
			flowLayoutPanel2.Controls.Add(new Label
			{
				Text = "Клуб для старта",
				AutoSize = true,
				Margin = new Padding(3, 7, 3, 3)
			});
			flowLayoutPanel2.Controls.Add(team);
            var leagues7=new CheckBox{Text="Динамический состав лиг",AutoSize=true,Margin=new Padding(6,7,3,3)};
            flowLayoutPanel2.Controls.Add(leagues7);
			flowLayoutPanel2.Controls.Add(button4);
			Button button5 = new Button();
			button5.Text = "Настройки страницы";
			button5.AutoSize = true;
			Button button6 = button5;
			flowLayoutPanel2.Controls.Add(button6);
			flowLayoutPanel2.SetFlowBreak(button6, true);
			Button button7 = new Button();
			button7.Text = "Достижения";
			button7.AutoSize = true;
			Button button8 = button7;
			Button button9 = new Button();
			button9.Text = "Звук и голы";
			button9.AutoSize = true;
			Button button10 = button9;
			Button remove = new Button
			{
				Text = "Удалить выбранное",
				AutoSize = true,
				ForeColor = Color.Firebrick,
				Enabled = false
			};
			flowLayoutPanel2.Controls.Add(ClubUi.Button(Nhl82.Is(game.Club)?"Заявка НХЛ":"Лицензирование",()=>{if(Nhl82.Is(game.Club))OpenCap82();else OpenLicensing7();},true));
            flowLayoutPanel2.Controls.Add(button8);
			flowLayoutPanel2.Controls.Add(button10);
			flowLayoutPanel2.Controls.Add(remove);
            flowLayoutPanel2.Controls.Add(ClubUi.Button("Совместная игра", () => { using(var lobby = new CoopLobby()) lobby.ShowDialog(dialog); }, true));
			Dictionary<string, DateTime> stamps = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
			Action selection = delegate
			{
				ListViewItem listViewItem = ((list.SelectedItems.Count == 1) ? list.SelectedItems[0] : null);
				remove.Enabled = listViewItem != null && IsSaveFile(listViewItem.Tag as string);
				Button button11 = load;
				bool enabled = (copy.Enabled = listViewItem != null && listViewItem.Tag != null && listViewItem.Name != "bad");
				button11.Enabled = enabled;
			};
			button8.Click += delegate
			{
				ShowTrophies(dialog);
			};
			button10.Click += delegate
			{
				if (!FocusDesk("Звук и голы"))
				{
					ArenaAudio.Configure(this);
				}
			};
			button6.Click += delegate
			{
				TabPage selectedTab = pages.SelectedTab;
				ConfigurePage(this, TabKey(selectedTab), PageButtons(selectedTab), delegate
				{
					ScaleWorkspace();
					ApplyOfficeTools();
				}, false);
			};
			Action<string> render = delegate(string select)
			{
				current.Text = SlotName(game) + "   ·   " + game.Date.ToString("dd.MM.yyyy") +
                    Environment.NewLine + "F6 — окна и разделы     ·     Alt + ← / → — назад и вперёд     ·     Ctrl + 0 — вернуть масштаб 100%";
				string[] array = ((previousSave == null) ? new string[0] : Enumerable.Range(0, 2).Select(previousSave).Where(File.Exists)
					.ToArray());
				IOrderedEnumerable<string> orderedEnumerable = Registry7.Opening.Concat(Registry7.Lower).Concat(Nhl82.Teams).SelectMany((int t) => Slots(t, true)).Concat(array).Distinct(StringComparer.OrdinalIgnoreCase)
					.OrderByDescending(File.GetLastWriteTimeUtc);
				list.Items.Clear();
				stamps.Clear();
				foreach (string item in orderedEnumerable)
				{
					stamps[item] = File.GetLastWriteTimeUtc(item);
					bool flag = Path.GetFileName(item).StartsWith("save-", StringComparison.Ordinal);
					try
					{
						int num, num2;
                        string text = Saves.Preview41(item, flag, out num, out num2);
                        if (string.IsNullOrWhiteSpace(text))
						{
							DateTime dateTime = Fixture.Start.AddDays(num2);
							text = Hockey.Clubs[num] + " · сезон " + Career.SeasonName((dateTime.Month >= 8) ? dateTime.Year : (dateTime.Year - 1));
						}
						ListViewItem listViewItem = new ListViewItem(new string[5]
						{
							text,
							Hockey.Clubs[num],
							game.DateOf(num2),
							flag ? "Ручная копия" : (array.Contains(item) ? "Версия 0.9 или раньше" : ((item == activeSave) ? "Открыта · авто" : "Автосохранение")),
							File.GetLastWriteTime(item).ToString("dd.MM HH:mm:ss")
						})
						{
							Tag = item
						};
						list.Items.Add(listViewItem);
						if (item == select)
						{
							listViewItem.Selected = true;
						}
					}
					catch (Exception ex)
					{
						list.Items.Add(new ListViewItem(new string[4]
						{
							Path.GetFileName(item),
							"—",
							"—",
							"Ошибка чтения"
						})
						{
							Name = "bad",
							Tag = item,
							ToolTipText = ex.Message
						});
					}
				}
				if (list.SelectedItems.Count == 0 && list.Items.Count > 0)
				{
					list.Items[0].Selected = true;
				}
				selection();
			};
			Action<Action> attempt = delegate(Action action)
			{
				try
				{
					if(Writable14())action();
				}
				catch (Exception ex)
				{
					Desk14.Note(dialog, ex.Message, "Операция с сохранением");
				}
			};
			button2.Click += delegate
			{
				attempt(delegate
				{
					if (!string.IsNullOrWhiteSpace(title.Text))
					{
						game.CareerName = title.Text.Trim();
					}
					Saves.Write(game, activeSave);
					Text = game.OfficeTitle11+"   /   "+SlotName(game);
					render(activeSave);
				});
			};
			copy.Click += delegate
			{
				attempt(delegate
				{
					if (list.SelectedItems.Count != 0)
					{
						string text = list.SelectedItems[0].Tag as string;
						if (text != null)
						{
							if (text == activeSave)
							{
								render(SaveSnapshot(title.Text));
							}
							else
							{
								Career career = Saves.Read(text);
								string text2 = NewSlot(career.Club, true);
								career.SaveLabel = (string.IsNullOrWhiteSpace(title.Text) ? ((career.SaveLabel ?? SlotName(career)) + " · копия") : title.Text.Trim());
								Saves.Write(career, text2);
								render(text2);
							}
						}
					}
				});
			};
			dialog.KeyPreview = true;
			dialog.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Escape)
				{
					dialog.Close();
				}
			};
			button4.Click += delegate
			{
				attempt(delegate
				{
                    var pick=new ChooseLeague73(team.SelectedIndex,leagues7.Checked);
                    string name=title.Text;
                    pick.Accepted14=()=>attempt(()=>StartCareer(pick.Team,name,pick.Dynamic));
                    ShowDesk(pick);
				});
			};
			load.Click += delegate
			{
				attempt(delegate
				{
					if (list.SelectedItems.Count != 0)
					{
						string text = list.SelectedItems[0].Tag as string;
						if (text != null)
						{
							bool flag = previousSave != null && Enumerable.Range(0, 2).Select(previousSave).Contains(text, StringComparer.OrdinalIgnoreCase);
							ResumeSlot(text, !flag && !Path.GetFileName(text).StartsWith("save-", StringComparison.Ordinal));
							dialog.Close();
						}
					}
				});
			};
			list.SelectedIndexChanged += delegate
			{
				selection();
			};
			remove.Click += delegate
			{
				attempt(delegate
				{
					if (list.SelectedItems.Count != 1)
					{
						return;
					}
					ListViewItem listViewItem = list.SelectedItems[0];
					string text = (string)listViewItem.Tag;
					string description = string.Join(" · ", from ListViewItem.ListViewSubItem v in listViewItem.SubItems
						select v.Text);
                    DateTime stamp=stamps[text];
                    string forecast=null;
                    // Inspect the exact same fallback path without deleting anything.
                    DeleteSlot(text,stamp,n=>{forecast=n;return false;});
                    Desk14.Ask(dialog,"Удаление сохранения","Удалить без возможности восстановления?\r\n\r\n"+
                        description+"\r\n\r\n"+forecast,()=>attempt(()=>{
                            if(!DeleteSlot(text,stamp,n=>n==forecast)){Desk14.Note(this,Stale14);return;}
                            if(dialog.IsDisposed)OpenCareerMenu();else render(activeSave);
                        }),()=>IsSaveFile(text) && File.GetLastWriteTimeUtc(text)==stamp);
				});
			};
			list.DoubleClick += delegate
			{
				load.PerformClick();
			};
			dialog.Controls.Add(list);
			dialog.Controls.Add(current);
			dialog.Controls.Add(flowLayoutPanel2);
			dialog.Shown += delegate
			{
				render(activeSave);
			};
			ShowDesk(dialog, delegate
			{
				render(activeSave);
			});
		}

		private void OpenClubBids(Player p)
		{
			if (p == null || p.Team != game.Club)
			{
				return;
			}
			Form f = new Form
			{
				Text = p.Name + " · оценки клубов",
				ClientSize = new Size(650, 485),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			SortableTable list = new SortableTable
			{
				Dock = DockStyle.Fill
			};
			SetupTable(list);
			list.Columns.Add("Клуб", 150);
			list.Columns.Add("Оценка, млн ₽", 125);
			list.Columns.Add("Возможность перехода", 270);

			Button sell = new Button
			{
				Dock = DockStyle.Bottom,
				Height = 38,
				Text = "Продать выбранному клубу",
				Enabled = false
			};
			list.SelectedIndexChanged += delegate
			{
				sell.Enabled = list.SelectedItems.Count == 1 && ((ClubBid)list.SelectedItems[0].Tag).Available;
			};
            var notes=new TextBox {Dock=DockStyle.Top,Height=138,Multiline=true,ReadOnly=true,
                BackColor=Color.White,ScrollBars=ScrollBars.Vertical};
			sell.Click += delegate
			{
                if(list.SelectedItems.Count!=1 || p.Team!=game.Club)return;
				ClubBid bid = (ClubBid)list.SelectedItems[0].Tag;
                Desk14.Ask(f,"Продажа игрока","Продать " + p.Name + " в " + Hockey.Clubs[bid.Buyer] + " за " + bid.Value + (game.Cross73(game.Club,bid.Buyer)?" млн ₽ при согласии игрока на новый контракт?\r\n":" млн ₽ с сохранением контракта?\r\n")+game.Preview41(null,p,0,0,0,-bid.Value),()=>{
                    var decision=NewOrder231("sell",p,confirm:true);
                    decision.Seller=bid.Buyer;
                    decision.Fee=bid.Value;
                    Decide231(decision);
                    if(p.Team!=game.Club)f.Close();else notes.Text=reply.Text;
                },()=>{
                    if(p.Team!=game.Club)return false;
                    var offer=Decision231.SalePrice(game,p,bid.Buyer);
                    return offer.Available && bid.Value==offer.Value;
                });
			};
			f.Controls.Add(list);
			f.Controls.Add(sell);
            f.Controls.Add(notes);
            void ReloadBids()
            {
                list.BeginUpdate();
                try
                {
                    sell.Enabled=false;
                    list.Items.Clear();
                    if(p.Team!=game.Club || !game.Players.Contains(p))
                    {
                        notes.Text=Stale14+" Игрок больше не в составе клуба.";
                        return;
                    }
                    notes.Text=game.MarketSummary(p);
                    foreach (ClubBid item in from t in game.Offices7
                        where t != game.Club
                        select Decision231.SalePrice(game,p,t) into b
                        orderby b.Available descending, b.Value descending
                        select b)
                    {
                        list.Items.Add(new ListViewItem(new string[3]
                        {
                            Hockey.Clubs[item.Buyer],
                            item.Value.ToString(),
                            item.Reason ?? "Готов купить"
                        })
                        {
                            Tag = item
                        });
                    }
                }
                finally{list.EndUpdate();}
            }
            ReloadBids();
            ShowDesk(f,ReloadBids);
		}

		private void OpenCoachCard(CoachCard card)
		{
			if (card == null)
			{
				Desk14.Note(this, "Для этого специалиста пока нет исторического досье.", "Тренерский штаб");
				return;
			}
			Form form = new Form
			{
				Text = "Досье · " + card.Name,
				Font = Font,
				ClientSize = new Size(780, 520),
				StartPosition = FormStartPosition.CenterParent
			};
			StaffCandidate staffCandidate = game.PeopleMarket.FirstOrDefault((StaffCandidate x) => x.Name == card.Name);
			string text = ((staffCandidate == null) ? "" : ("Оценка в карьере   " + game.Grade(staffCandidate) + "/100    ·    " + Career.SeasonName(game.SeasonYear) + "\r\n" + game.Evaluation(staffCandidate) + "\r\n\r\n"));
			RichTextBox richTextBox = new RichTextBox();
			richTextBox.Dock = DockStyle.Fill;
			richTextBox.ReadOnly = true;
			richTextBox.BackColor = Color.White;
			richTextBox.BorderStyle = BorderStyle.None;
			richTextBox.Font = Font;
			richTextBox.Text = text + game.Development18(card.Name,game.Club) + "\r\n" + Career.SpecialtyNote41(staffCandidate) + "\r\n\r\n" + card.Dossier();
			RichTextBox richTextBox2 = richTextBox;
			richTextBox2.LinkClicked += delegate(object s, LinkClickedEventArgs e)
			{
				Uri result;
				if (Uri.TryCreate(e.LinkText, UriKind.Absolute, out result) && result.Scheme == Uri.UriSchemeHttps)
				{
					try
					{
						Process.Start(new ProcessStartInfo(result.AbsoluteUri)
						{
							UseShellExecute = true
						});
					}
					catch (Win32Exception)
					{
						Desk14.Note(form, result.AbsoluteUri);
					}
				}
			};
			form.Padding = new Padding(14);
			form.Controls.Add(richTextBox2);
			if(staffCandidate!=null)form.Controls.Add(CoachJobsButton9(staffCandidate));
			ShowDesk(form);
		}

		private static int MailCategory(ClubMessage m)
		{
			if (m.Staff64 != null) return 2;
			switch (m.Subject)
			{
			case "Предложение обмена":
			case "Ответ по предложению":
			case "Решение по контракту":
			case "Переговоры завершены":
			case "Конкуренция за игрока":
				return 1;
			case "Запрос на усиление":
			case "План на сборы":
			case "Ответ по игровой системе":
				return 2;
			case "Обещанная роль":
			case "Разговор о работе с тренером":
			case "После подписания":
				return 3;
			case "Итог разговора":
			case "Взаимопонимание в звене":
				return 4;
			default:
				return 5;
			}
		}

		private static ComboBox Choice(string[] values)
		{
			ComboBox comboBox = new ComboBox();
			comboBox.DropDownStyle = ComboBoxStyle.DropDownList;
			comboBox.Width = 152;
			ComboBox comboBox2 = comboBox;
			comboBox2.Items.AddRange(values);
			comboBox2.SelectedIndex = 0;
			return comboBox2;
		}

		private static NumericUpDown Number(int low, int high)
		{
			NumericUpDown numericUpDown = new NumericUpDown();
			numericUpDown.Width = 76;
			numericUpDown.Minimum = low;
			numericUpDown.Maximum = high;
			numericUpDown.Value = low;
			return numericUpDown;
		}

		private static void Place(Control parent, Control child, int x, int y, int w, int h)
		{
			child.SetBounds(x, y, w, h);
			parent.Controls.Add(child);
		}

		private static Label LabelAt(Control par, string label, int x, int y, int w, int h)
		{
			Label label2 = new Label();
			label2.Text = label;
			Label label3 = label2;
			Place(par, label3, x, y, w, h);
			return label3;
		}

		private Button ActionAt(Control par, string caption, int x, int y, int w, EventHandler action)
		{
			Button button = new Button();
			button.Text = caption;
			button.FlatStyle = FlatStyle.Flat;
			button.BackColor = blue;
            button.ForeColor = Color.White;
            button.Cursor=Cursors.Hand;
            button.EnabledChanged+=(s,e)=>button.BackColor=button.Enabled?blue:Color.FromArgb(224,233,240);
            Button button2 = button;
			button2.FlatAppearance.BorderSize = 0;
			button2.Click += action;
			Place(par, button2, x, y, w, 34);
			return button2;
		}

		private void Title(Label l, int size)
		{
			l.Font = new Font("Segoe UI", size, FontStyle.Bold);
			l.ForeColor = ink;
		}

		public Office()
			: this(Saves.FileFor, Saves.PreviousFileFor)
		{
		}

		internal Office(Func<int, string> savePath, Func<int, string> previousSave = null, int? openingSeed = null)
		{
			this.savePath = savePath;
			this.previousSave = previousSave;
			Text = Snapshots11.Title;
			base.AutoScaleMode = AutoScaleMode.None;
			Font = new Font("Segoe UI", 10f);
			BackColor = Color.FromArgb(244, 246, 247);
			base.ClientSize = new Size(1040, 690);
			MinimumSize = new Size(640, 440);
			base.StartPosition = FormStartPosition.CenterScreen;
			base.Controls.Add(viewport);
			viewport.Controls.Add(canvas);
            pinned21.Controls.Add(menu21);
            Controls.Add(pinned21);
			canvas.Size = base.ClientSize;
			Panel panel = new Panel
			{
				BackColor = ink
			};
			Place(menu21, panel, 0, 0, 1040, 76);
			header.TextAlign = ContentAlignment.MiddleCenter;
			header.ForeColor = Color.White;
			Place(panel, header, 88, 9, 134, 54);
			EventHandler action = delegate
			{
				OpenCareerMenu();
			};
			ActionAt(panel, "Карьера", 227, 18, 103, action);
			Place(panel, club, 345, 24, 158, 32);
			advanceDay = ActionAt(panel, "Следующий день", 517, 18, 161, delegate
			{
				ManualDay(this);
			});
			finances.ForeColor = Color.White;
			finances.TextAlign=ContentAlignment.MiddleLeft;
            Place(panel, finances, 690, 4, 246, 64);
			Label label = LabelAt(panel, "Масштаб", 940, 4, 87, 22);
			label.ForeColor = Color.White;
			zoom.SelectedIndex = 1;
			Place(panel, zoom, 940, 29, 83, 30);
			BuildAgenda();
			TabControl tabs = new TabControl();
			Place(canvas, tabs, 15, 0, 1010, 565);
			TabPage tabPage = new TabPage("Мой состав");
			TabPage tabPage2 = new TabPage("Рынок");
			TabPage tabPage3 = new TabPage("Тренерский штаб");
			TabPage tabPage4 = new TabPage("Лента дня");
			TabPage[] array = new TabPage[9] { tabPage, tabPage2, inbox, tabPage4, tabPage3, scouting, recruiting, tactics, stats21 };
			foreach (TabPage tabPage5 in array)
			{
				tabPage5.BackColor = Color.White;
				tabs.TabPages.Add(tabPage5);
			}
			InitNavigation(tabs, panel);
			BuildMatchDesk();
			BuildTraining(tabs);
			Label l = LabelAt(tabPage, "Мой состав", 16, 12, 153, 38);
			Title(l, 16);
			TermHelp21.Mark(LabelAt(tabPage,"Оценка",172,21,68,25),TermHelp21.Rating);
            Place(tabPage,healthy21,245,16,101,29);
            Place(tabPage,positionFilter,350,17,151,30);
            positionFilter.AccessibleName="Амплуа";
            healthy21.CheckedChanged+=(s,e)=>{
                if(!refreshing && game!=null)Preserve14(this,()=>RefreshAll(Selected?.Id));
            };
			positionFilter.SelectedIndexChanged += delegate
			{
				if (!refreshing && game != null)
				{
                    Preserve14(this,()=>RefreshAll(Selected?.Id));
				}
			};
			roster.View = View.Details;
			roster.FullRowSelect = true;
			roster.HideSelection = false;
			roster.MultiSelect = false;
			roster.ShowItemToolTips = true;
			roster.Columns.Add("Хоккеист", 157);
			roster.Columns.Add("Статус", 84);
			roster.Columns.Add("К игре", 74);
			roster.Columns.Add("Травма", 146);
			roster.Columns.Add("№", 38);
			roster.Columns.Add("Амплуа", 111);
			roster.Columns.Add("Оценка", 72);
			roster.Columns.Add("Освоение", 87);
			roster.Columns.Add("Зарплата, млн ₽", 205);
			roster.Columns.Add("На рынке", 122);
			AddPlayerColumns41(roster, 6);
            roster.Columns[12].Width=62;
            roster.Columns[2].DisplayIndex=3;
            roster.Columns[5].DisplayIndex=4;
			BuildTasks26(tabPage);
            Place(tabPage, roster, 16, 102, 485, 318);
			Panel panel2 = new Panel
			{
				AutoScroll = true
			};
			Place(tabPage, rosterMap, 520, 102, 328, 148);
			Place(tabPage, panel2, 520, 256, 328, 109);
			rosterCard.AutoSize = true;
			rosterCard.MaximumSize = new Size(298, 0);
			panel2.Controls.Add(rosterCard);
			Place(tabPage, portrait, 851, 102, 112, 115);
			portrait.Paint += delegate(object s, PaintEventArgs e)
			{
				if (portrait.Image == null && portrait.Tag != null)
				{
					TextRenderer.DrawText(e.Graphics, "Фото пока нет", Font, portrait.ClientRectangle, Color.SlateGray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
				}
			};
			ActionAt(tabPage,"Продлить",851,273,134,delegate{
                Player p=SelectedFrom(roster);if(p==null){rosterNote.Text="Выберите хоккеиста в таблице.";return;}
                if(p.Relief||p.JuniorRights){rosterNote.Text="Это игрок резерва. Подписание доступно при постоянном вызове.";return;}
                OpenRenewal41(p);
            });
            academyButton82=ActionAt(tabPage,"Академия",851,323,134,(s,e)=>{if(Nhl82.Is(game.Club))OpenCap82();else OpenAcademy41();});
            ActionAt(tabPage, "Сменить номер", 851, 223, 134, delegate
			{
				EditNumber(SelectedFrom(roster));
			});
			Place(tabPage, rosterNote, 16, 425, 480, 51);
			ActionAt(tabPage, "История и статистика", 16, 482, 265, delegate
			{
				OpenPlayerHistory(SelectedFrom(roster));
			});
			tradeButton82=ActionAt(tabPage, "Сделки и отказы ▾", 294, 482, 204, delegate
			{
				var selected=SelectedFrom(roster);
                if(selected!=null)ShowActions42(tradeButton82,new Point(0,tradeButton82.Height),selected.Id);
                else if(Nhl82.Is(game.Club))OpenTrade82();
                else Desk14.Note(this,"Выберите хоккеиста в составе.");
			});
			ActionAt(tabPage, "Центр скаутинга", 520, 376, 215, delegate
			{
				OpenScoutHubV2();
			});
			ActionAt(tabPage, "Физическая форма", 520, 429, 215, delegate
			{
				OpenProgress(true);
			});
			reserveButton82=ActionAt(tabPage, "ВХЛ и резерв", 748, 429, 205, delegate
			{
				OpenFarm();
			});
			ActionAt(tabPage, "Стили и условия", 748, 376, 205, delegate
			{
				OpenProfile(SelectedFrom(roster));
			});
			roster.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
					ShowRosterCard();
				}
			};
			ActionAt(tabPage, "Характеристики", 520, 482, 210, delegate
			{
				OpenAttributes(SelectedFrom(roster));
			});
			statsButton82=ActionAt(tabPage, "База КХЛ", 748, 482, 205, delegate
			{
				if(game.HasNhl82){Overview24();return;}
				string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "KHL_2026-08-01_research.json");
				if (!File.Exists(path))
				{
					Desk14.Note(this, "Распакуйте файл базы рядом с приложением.", "База КХЛ");
				}
				else
				{
					ShowDesk(new ResearchBook(path));
				}
			});
			draftButton82=ActionAt(tabPage, "Выпускники школы", 520, 12, 215, delegate
			{
				OpenDraft();
			});
			ActionAt(tabPage, "Динамика сезона", 747, 12, 215, delegate
			{
				OpenProgress();
			});
			players.View = View.Details;
			players.FullRowSelect = true;
			players.MultiSelect = false;
			players.HideSelection = false;
			BuildMarket(tabPage2, tabs);
			ActionAt(tabPage3, "Раздевалка", 290, 25, 114, delegate
			{
				OpenRoom();
			});
			Label l2 = LabelAt(tabPage3, "Штаб клуба", 22, 23, 145, 44);
			Title(l2, 16);
			ActionAt(tabPage3, "Договоры", 410, 25, 116, (s,e)=>OpenClub232("staff"));
			ActionAt(tabPage3, "Консультация", 737, 25, 132, (s,e)=>Consult64(null));
			ActionAt(tabPage3, "Подбор", 875, 25, 100, delegate
			{
				ConsultHead();
			});
			ActionAt(tabPage3, "Досье тренера", 540, 25, 190, delegate
			{
				StaffCandidate staffCandidate = game.PeopleMarket.FirstOrDefault((StaffCandidate x) => x.Name == game.HeadName(game.Club));
				if (staffCandidate != null)
				{
					OpenEntity(this, staffCandidate);
				}
				else
				{
					OpenStaffMarket(0);
				}
			});
			Place(tabPage3, staff, 23, 81, 946, 221);
			Place(tabPage3, style, 23, 320, 205, 30);
			ActionAt(tabPage3, "Обсудить смену стиля", 238, 316, 216, delegate
			{
				string text = Decide231(NewOrder231("style",option:style.SelectedIndex));
				Desk14.Note(this, text, "Ответ тренера");
			});
			ActionAt(tabPage3, "Встреча с психологом", 466, 316, 213, delegate
			{
				OpenPsychologist();
			});
			ActionAt(tabPage3, "Карьеры", 689, 316, 104, (s,e)=>OpenCoachDesk9());
			ActionAt(tabPage3, "Рынок тренеров", 801, 316, 167, delegate
			{
				OpenStaffMarket();
			});
			Place(tabPage3, staffRoles, 23, 373, 925, 136);
			quotaButton=ActionAt(tabPage3, "Легионеры", 169, 25, 115, delegate
			{
				OpenForeignDesk();
			});
			Title(LabelAt(tabPage4, "События дня", 16, 14, 400, 40), 16);
			Place(tabPage4, newsDay, 16, 63, 175, 30);
			Place(tabPage4, newsResults, 205, 63, 510, 30);
			newsResultButton = ActionAt(tabPage4, "Итоги матча", 729, 60, 229, delegate
			{
				if (newsResults.SelectedIndex >= 0)
					ShowMatchResult(newsMatches[newsResults.SelectedIndex]);
			});
			newsResultButton.Visible = false;
			PlaceLinkedText(tabPage4, journal, 16, 108, 942, 390);
			newsDay.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
					ShowNews();
				}
			};
			letters.View = View.Details;
			letters.FullRowSelect = true;
			letters.HideSelection = false;
			letters.MultiSelect = false;
			letters.Columns.Add("Дата", 65);
			letters.Columns.Add("Отправитель", 183);
			letters.Columns.Add("Тема", 183);
			letters.Columns.Add("Статус", 100);
			Place(inbox, mailCategory, 15, 17, 277, 30);
			ActionAt(inbox, "Совет штаба", 297, 13, 132, (s,e)=>Consult64(null));
			ActionAt(inbox, "Прочесть все", 433, 13, 124, delegate
			{
                Decide231(NewOrder231("readAll"));
			});
			mailCategory.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
                    Preserve14(this,()=>RefreshAll(Selected?.Id));
				}
			};
			Place(inbox, letters, 15, 53, 546, 403);
			PlaceLinkedText(inbox, letterBody, 568, 24, 408, 265);
			answer = ActionAt(inbox, "Принять к сведению", 580, 344, 202, delegate
			{
				ClubMessage msg = SelectedLetter;
                if(msg==null)return;
                string choice=response.Visible?response.Text:AnswerFor(msg);
                if(msg.Staff64!=null)Consult64(msg);
                else if(msg.Package42!=null)OpenPackage42(msg);
                else if(response.Visible && choice=="Отстранить главного тренера")
                {
                    var order=Mail231(msg,"reply",Array.IndexOf(Projection.Replies23(msg),choice));
                    Desk14.Ask(this,"Смена тренера","Расторгнуть контракт с "+msg.CoachAtIssue+
                        "? До нового назначения командой будет управлять и. о.",()=>Decide231(order),
                        ()=>game.Inbox.Contains(msg) && game.HeadName(game.Club)==msg.CoachAtIssue);
                }
                else Answer231(msg,msg.Subject=="Предложение обмена"?"Принять обмен":choice);
			});
			decline = ActionAt(inbox, "Отказаться", 794, 344, 155, delegate
			{
				ClubMessage msg = SelectedLetter;
				if (msg != null && msg.Subject == "Предложение обмена")
				{
					Answer231(msg,"Отказаться");
				}
			});
			decline.Visible = false;
			counter = ActionAt(inbox, "Контрпредложение", 580, 391, 369, delegate
			{
				OpenCounter(SelectedLetter);
			});
			counter.Visible = false;
			Place(inbox, response, 580, 302, 370, 30);
			letters.DoubleClick+=(s,e)=>{
				var msg=SelectedLetter;
				if(msg?.Staff64!=null && string.IsNullOrEmpty(msg.Resolution))Consult64(msg);
                if(msg?.Subject==Alerts26.Subject)ShowStars26();
                if(msg?.Subject=="Отчёт готов")OpenScoutReportV2(Resolve42(msg.PlayerId));
                if(msg?.Subject==Career.ListingSubject87 && Resolve42(msg.PlayerId) is Player own && own.Team==game.Club)
                    Listing87(own,game.Ad87(own)?.Sale==true);
				if(msg?.Subject?.StartsWith("Новые лимиты ·")==true)Budget5();
				if(msg?.Subject?.StartsWith("Итоги сезона ·")==true)HistoryWindow5(1,year:History5.Year(msg.Day));
			};
			Title(LabelAt(tactics, "Решение главного тренера", 16, 12, 425, 40), 16);
            TermHelp21.Mark(LabelAt(tactics,"Освоение стиля",454,21,246,25),
                "Как хорошо игрок знает схему команды. Вы можете предложить сочетание, окончательный состав выберет тренер.");
			ActionAt(tactics,"Тактическая роль",749,12,218,(s,e)=>OpenTactics42(SelectedFrom(lines))).Name="LineRoles42";
			SetupTable(lines);
			lines.Columns.Add("Место", 120);
			lines.Columns.Add("Хоккеист", 186);
			lines.Columns.Add("Амплуа", 114);
			lines.Columns.Add("Освоение", 95);
			lines.Columns.Add("Тактическая роль", 178);
			Place(tactics, lines, 16, 66, 715, 343);
			Place(tactics, benchPolicy, 749, 72, 225, 243);
			lines.MouseMove += delegate(object s, MouseEventArgs e)
			{
				ListViewHitTestInfo listViewHitTestInfo = lines.HitTest(e.Location);
				lines.Cursor = listViewHitTestInfo.Item?.Tag is Player ? Cursors.Hand : Cursors.Default;
			};
			lines.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Return && SelectedFrom(lines) != null)
				{
					OpenProfile(SelectedFrom(lines));
				}
			};
			lines.SelectedIndexChanged += delegate
			{
				if (!refreshing && game != null)
				{
					DescribeSelection();
				}
			};
			ActionAt(tactics, "Статистика лиг", 749, 375, 218, (s,e)=>{if(game.HasNhl82)Overview24();else OpenStats41();});
			ActionAt(tactics, "Спецбригады", 749, 325, 218, delegate
			{
				ViewBrigades();
			});
			ActionAt(tactics, "Предложить тройку", 16, 427, 202, (s, e) => OpenCombination(false));
            ActionAt(tactics, "Предложить пару", 226, 427, 180, (s, e) => OpenCombination(true));
            ActionAt(tactics, "Просить о месте", 414, 427, 164, delegate
			{
				Player p = SelectedFrom(lines);
				if (p != null)
				{
					lineReply.Text = Decide231(NewOrder231("discuss",p));
				}
			});
			ActionAt(tactics, "Статистика", 586, 427, 201, delegate
			{
				tabs.SelectedTab = stats21;
			});
			ActionAt(tactics, "Планы клубов", 795, 427, 175, delegate
			{
				OpenClubPlans();
			});
			Place(tactics, lineReply, 16, 473, 940, 54);
			letters.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
					ShowLetter();
				}
			};
			Title(LabelAt(scouting, "Мои скауты", 16, 16, 230, 40), 16);
            TermHelp21.Mark(LabelAt(scouting,"Точность отчёта",268,24,280,25),
                "Сравните разброс оценки, дату и доплату до назначения скаута. Чем меньше разброс, тем точнее оценка.");
			ActionAt(scouting,"Задания, отчёты и наблюдение",630,16,329,(s,e)=>OpenScoutTab36(1));
			Place(scouting, specialists, 16, 67, 230, 112);
			Place(scouting, scoutDetails, 265, 68, 680, 85);
			hire = ActionAt(scouting, "Рынок и договоры", 265, 158, 205, delegate
			{
				OpenScoutMarket();
			});
			Place(scouting, targetName, 16, 215, 230, 68);
			Place(scouting, taskDetails, 265, 213, 690, 59);
			assign = ActionAt(scouting, "Выбрать скаута", 265, 278, 205, delegate
			{
				OpenScoutPickerV2(scoutTarget);
			});
			Place(scouting, scoutReply, 16, 316, 925, 36);
			Place(scouting, activeTitle, 16, 355, 930, 25);
			SetupTable(assignments);
			assignments.Columns.Add("Хоккеист", 245);
			assignments.Columns.Add("Скаут", 228);
			assignments.Columns.Add("Статус", 133);
			assignments.Columns.Add("Отчёт к", 160);
			assignments.Columns.Add("Осталось", 135);
			Place(scouting, assignments, 16, 383, 937, 137);
			scoutOffer = ActionAt(scouting, "К переговорам", 690, 278, 200, delegate
			{
				OpenNegotiation36(SelectedFrom(assignments) ?? scoutTarget);
			});
			assignments.SelectedIndexChanged += delegate
			{
				Player player = SelectedFrom(assignments) ?? scoutTarget;
				scoutOffer.Enabled = player != null && OfferIssue36(player)==null;
			};
			specialists.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
					ShowScout();
				}
			};
			interestTitle26=LabelAt(recruiting,"Интересы и отчёты",16,12,318,38);
            Title(interestTitle26,16);
            BuildStars26();
			Place(recruiting, shortlistMode, 16, 65, 210, 30);
			searchTitle26=LabelAt(recruiting, "Поиск по имени", 250, 68, 145, 26);
			Place(recruiting, nameFilter, 394, 65, 240, 30);
			SetupTable(shortlist);
			report26=ActionAt(recruiting,"Отчёт или наблюдение",702,61,239,(s,e)=>{var p=ShortlistPlayer;if(p!=null && game.Best(p)!=null)OpenScoutReportV2(p);else OpenScoutPickerV2(p);});
			shortlist.Columns.Add("Хоккеист", 147);
			shortlist.Columns.Add("Клуб", 113);
			shortlist.Columns.Add("Наблюдение", 121);
            shortlist.Columns.Add("★",38).DisplayIndex=0;
            shortlist.Columns.Add("Оценка",65);
            shortlist.Columns.Add("Клубу",85);
			Place(recruiting, shortlist, 16, 115, 594, 320);
			Place(recruiting, reportBody, 622, 115, 348, 320);
			Place(recruiting, shortlistNote, 16, 443, 945, 32);
			shortlistInterest = ActionAt(recruiting, "Убрать из интересов", 16, 486, 211, delegate
			{
				Mark(ShortlistPlayer);
			});
			shortlistAssign = ActionAt(recruiting, "Выбрать скаута", 244, 486, 200, delegate
			{
				OpenScoutPickerV2(ShortlistPlayer);
			});
			shortlistProfile = ActionAt(recruiting, "Стили и условия", 461, 486, 205, delegate
			{
				OpenProfile(ShortlistPlayer);
			});
			shortOffer = ActionAt(recruiting, "К переговорам", 690, 486, 220, delegate
			{
				OpenNegotiation36(ShortlistPlayer);
			});
			shortlist.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
					ShowShortlistPlayer();
				}
			};
			shortlistMode.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
					RefreshShortlist();
				}
			};
			nameFilter.TextChanged += delegate
			{
				if (!refreshing)
				{
					RefreshShortlist();
				}
			};
			tabs.SelectedIndexChanged += delegate
			{
                if(tabs.SelectedTab==tabPage2 && pendingMarket21)ApplyMarket();
				ShowRosterCard();
				Details();
				ShowLetter();
				if (tabs.SelectedTab == recruiting)
				{
					RefreshShortlist();
				}
			};
			players.SelectedIndexChanged += delegate
			{
				if (!refreshing && Selected != null)
				{
					Defaults();
					Details();
				}
			};
			NumericUpDown[] array2 = new NumericUpDown[3] { wage, years, fee };
			foreach (NumericUpDown numericUpDown in array2)
			{
				numericUpDown.ValueChanged += delegate
				{
					Preview();
				};
			}
			role.SelectedIndex = 1;
			role.SelectedIndexChanged += delegate
			{
				Preview();
			};
			club.SelectedIndexChanged += delegate
			{
				if (!refreshing)
				{
                    if(Running14){refreshing=true;club.SelectedIndex=game.Club;refreshing=false;Writable14();return;}
					OpenCareer(club.SelectedIndex);
				}
			};
			BindMenu21();
			CaptureLayout(canvas);
            CaptureLayout(matchTab);
			BindTables41();
			BuildEconomy();
            BuildStatistics21();
			ScoutPicker42=PlayerScoutActionV2;
			BindPlayerActions42(this);
			using (Graphics graphics = CreateGraphics())
			{
				float num2 = graphics.DpiX / 96f;
				Rectangle workingArea = Screen.FromControl(this).WorkingArea;
				base.ClientSize = new Size(Math.Min((int)(1040f * num2), workingArea.Width - 32), Math.Min((int)(690f * num2), workingArea.Height - 72));
			}
			viewport.ClientSizeChanged += delegate
			{
				ScaleWorkspace();
			};
			zoom.SelectedIndexChanged += delegate
			{
				ScaleWorkspace();
			};
			int idx = (from t in Registry7.Opening.Concat(Registry7.Lower).Concat(Nhl82.Teams)
				where Latest(t) != null
				orderby File.GetLastWriteTimeUtc(Latest(t)) descending
				select t).FirstOrDefault();
            bool first14=previousSave!=null && Latest(idx)==null;
            if(!first14)OpenCareer(idx);
            Shown+=delegate {
                if(!first14)
                {
                    ScaleWorkspace();RefreshAll(null);Defaults();Details();
                    return;
                }
                // No world exists yet. The picker and the camp list share the normal UI loop.
                Hide();
                var pick=new ChooseLeague73();
                bool chosen=false;
                pick.FormClosed+=(s,e)=>{if(!chosen && !closingDesks)BeginInvoke(new Action(Exit14));};
                pick.Accepted14=()=>{
                    if(chosen || pick.IsDisposed)return;
                    try
                    {
                        var fresh=Career.NewOffice31(pick.Team,openingSeed,solo73:true);
                        fresh.Enable7(pick.Dynamic);
                        string file=NewSlot(pick.Team,false);
                        Saves.Write(fresh,file);
                        chosen=true;
                        Activate(fresh,file);
                        Show();Desk14.Raise(this);
                        Opened14?.Invoke();
                    }
                    catch(Exception ex) when(!chosen){Desk14.Note(this,ex.Message,"Новая карьера");}
                };
                ShowDesk(pick);
            };
		}

		private void CaptureLayout(Control parent)
		{
			foreach (Control control in parent.Controls)
			{
				if (!(control is TabPage) && control != rosterCard && control != card && control != terms && control != journal && control != letterBody)
				{
					designBounds[control] = control.Bounds;
				}
				ListView listView = control as ListView;
				if (listView != null)
				{
					foreach (ColumnHeader column in listView.Columns)
					{
						columnSizes[column] = column.Width;
					}
				}
				if (control is Panel || control is TabControl)
				{
					CaptureLayout(control);
				}
			}
		}

		private void ScaleWorkspace()
		{
            if(layingOut || zoom.SelectedIndex<0 || viewport.ClientSize.Width<=0)return;
            using(var graphics=CreateGraphics())LayoutWorkspace21(graphics.DpiX,graphics.DpiX);
        }

        // Layout uses device pixels. Point sizes must be converted for the rendering surface.
        void LayoutWorkspace21(float layoutDpi,float surfaceDpi)
        {
			CaptureTableEdits41();
			layingOut = true;
			try
			{
                float num=surfaceDpi/96f;
				float num2 = (new float[4] { 0.85f, 1f, 1.25f, 1.5f })[zoom.SelectedIndex] * (layoutDpi/96f);
				SizeMenu21(num,num2);
                Size autoScrollMinSize = new Size((int)Math.Ceiling(1000f * num2), (int)Math.Ceiling(560f * num2));
				viewport.AutoScrollMinSize = autoScrollMinSize;
				int num3 = Math.Max(autoScrollMinSize.Width, viewport.ClientSize.Width);
				int num4 = Math.Max(autoScrollMinSize.Height, viewport.ClientSize.Height);
				double num5 = (double)num3 / 1040.0;
				double num6 = (double)num4 / 565.0;
				canvas.SuspendLayout();
				try
				{
					canvas.Size = new Size(num3, num4);
					if (lastScale != num2 || normalFont==null || Math.Abs(normalFont.Size-10f*num2/num)>.01f)
					{
						Font font = normalFont;
						Font font3 = sectionFont;
						normalFont = new Font("Segoe UI", 10f * num2 / num);
						sectionFont = new Font("Segoe UI", 17f * num2 / num, FontStyle.Bold);
						canvas.Font = normalFont;
                        foreach(TabPage page in pages.TabPages)page.Font=normalFont;
                        matchTab.Font = normalFont;
						foreach (Control item in designBounds.Keys.Where((Control c) => c.Font.Bold))
						{
							item.Font = sectionFont;
						}
						if (font != null)
						{
							font.Dispose();
							font3.Dispose();
						}
						lastScale = num2;
					}
					foreach (KeyValuePair<Control, Rectangle> designBound in designBounds)
					{
						Rectangle rectangle = UserBounds(designBound.Key, designBound.Value);
						designBound.Key.SetBounds((int)Math.Round((double)rectangle.X * num5), (int)Math.Round((double)rectangle.Y * num6), (int)Math.Round((double)rectangle.Width * num5), (int)Math.Round((double)rectangle.Height * num6));
					}
					ScaleTables41(Math.Max((double)num2, num5));
					FitRosterPositions();
                    FitTasks26();
                    FitStars26();
					rosterCard.MaximumSize = new Size(Math.Max(60, rosterCard.Parent.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 3), 0);
					foreach (ListViewItem item2 in lines.Items)
					{
						item2.SubItems[1].Font = LinkFont(lines.Font);
					}
				}
				finally
				{
					canvas.ResumeLayout();
				}
			}
			finally
			{
				layingOut = false;
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				DisposeNotifications();
                if(matchTab.Parent==null)matchTab.Dispose();
				CloseDesks();
				Application.RemoveMessageFilter(this);
			}
			if (disposing && portrait.Image != null)
			{
				portrait.Image.Dispose();
				portrait.Image = null;
			}
			base.Dispose(disposing);
			if (disposing && normalFont != null)
			{
				normalFont.Dispose();
				menuFont21?.Dispose();
                dateFont21?.Dispose();
				sectionFont.Dispose();
				normalFont = null;
			}
		}

		private void OpenFriendlySheet()
		{
			if (game.PendingFixtures)
			{
				ManualDay(this);
				return;
			}
			if (game.MatchesOn(game.Day).Any())
			{
				OpenMatch();
				return;
			}
			int day = game.Day;
			Form dialog = new Form
			{
				Text = "Контрольный матч · " + game.DateOf(game.Day),
				Font = Font,
				ClientSize = new Size(520, 365),
				MinimumSize = new Size(420, 340),
				StartPosition = FormStartPosition.CenterParent
			};
			Label label = new Label();
			label.Dock = DockStyle.Top;
			label.Height = 66;
			label.Padding = new Padding(10);
			label.Text = "Отметьте только тех, кто выходил на лёд. За дату можно учесть один контрольный матч клуба. Сегодняшний протокол можно исправить.";
			Label value = label;
			CheckedListBox list = new CheckedListBox
			{
				Dock = DockStyle.Fill,
				CheckOnClick = true
			};
			List<Player> squad = (from p in game.Players
				where p.Team == game.Club && p.ReturnDay <= game.Day
				orderby p.Name
				select p).ToList();
			foreach (Player item in squad)
			{
				list.Items.Add(item.Name, item.AppearanceDays.Contains(game.Day));
			}
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Bottom;
			flowLayoutPanel.Height = 49;
			flowLayoutPanel.FlowDirection = FlowDirection.RightToLeft;
			flowLayoutPanel.Padding = new Padding(5);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			Button button = new Button();
			button.Text = "Сохранить";
			button.AutoSize = true;
			button.DialogResult = DialogResult.OK;
			Button button2 = button;
			Button button3 = new Button();
			button3.Text = "Отмена";
			button3.AutoSize = true;
			button3.DialogResult = DialogResult.Cancel;
			Button button4 = button3;
			flowLayoutPanel2.Controls.Add(button2);
			flowLayoutPanel2.Controls.Add(button4);
			dialog.Controls.Add(list);
			dialog.Controls.Add(value);
			dialog.Controls.Add(flowLayoutPanel2);
			dialog.AcceptButton = button2;
			dialog.CancelButton = button4;
			button4.Click += delegate
			{
				dialog.Close();
			};
			button2.Click += delegate
			{
				if (game.Day == day && !game.MatchesOn(day).Any())
				{
                    var order=NewOrder231("friendly",confirm:true);
                    var ids=list.CheckedIndices.Cast<int>().Select(i=>squad[i].Id).ToArray();
                    order.Take=ids.Length==0?null:ids;
                    Decide231(order);
				}
				dialog.Close();
			};
			ShowDesk(dialog, delegate
			{
				if (game.Day != day || game.MatchesOn(day).Any())
				{
					dialog.Close();
				}
			});
		}

		private void OpenOdds()
		{
            if(!TesterView21.Enabled)return;
			Form form = new Form();
			form.Name="Tester21";
            form.Text = "Вероятности за 60 минут";
			form.Font = Font;
			form.ClientSize = new Size(570, 255);
			form.StartPosition = FormStartPosition.CenterParent;
			Form form2 = form;
			LabelAt(form2, "Разница силы", 15, 15, 152, 29);
			NumericUpDown delta = Number(-30, 30);
			delta.Value = 10m;
			Place(form2, delta, 15, 54, 100, 30);
			LabelAt(form2, "База голов на клуб", 180, 15, 183, 29);
			NumericUpDown baseline = Number(1, 4);
			baseline.DecimalPlaces = 1;
			baseline.Increment = 0.1m;
			baseline.Value = 2.5m;
			Place(form2, baseline, 180, 54, 105, 30);
			LabelAt(form2, "Делитель разницы сил", 360, 15, 205, 29);
			NumericUpDown sensitivity = Number(30, 100);
			sensitivity.Value = 50m;
			Place(form2, sensitivity, 360, 54, 105, 30);
			Label result = LabelAt(form2, "", 15, 110, 535, 136);
			Action update = delegate
			{
				MatchOdds matchOdds = MatchOdds.Calculate((int)delta.Value, (double)baseline.Value, (double)sensitivity.Value);
				result.Text = string.Format("Ожидаемые голы   {0:F2}  /  {1:F2}\r\nПобеда первой   {2:P1}     Ничья   {3:P1}     Победа второй   {4:P1}\r\n\r\nЧем больше делитель, тем ближе шансы команд. Проценты относятся к основному времени.", matchOdds.HomeGoals, matchOdds.AwayGoals, matchOdds.HomeWin, matchOdds.Draw, matchOdds.AwayWin);
			};
			NumericUpDown[] array = new NumericUpDown[3] { delta, baseline, sensitivity };
			foreach (NumericUpDown numericUpDown in array)
			{
				numericUpDown.ValueChanged += delegate
				{
					update();
				};
			}
			update();
			ShowDesk(form2);
		}

		private void OpenLegacyAttributes(Player p)
		{
			if (p == null)
			{
				return;
			}
			Form form = new Form();
			form.Text = p.Name + " · Телосложение и прогноз";
			form.Font = Font;
			form.ClientSize = new Size(744, 535);
			form.MinimumSize = new Size(540, 390);
			form.StartPosition = FormStartPosition.CenterParent;
			Form form2 = form;
			SortableTable sortableTable = new SortableTable();
			sortableTable.Dock = DockStyle.Fill;
			SortableTable sortableTable2 = sortableTable;
			SetupTable(sortableTable2);
			sortableTable2.Columns.Add("Характеристика", 235);
			sortableTable2.Columns.Add("Сейчас", 100);
			sortableTable2.Columns.Add("Через 2 сезона", 155);
			sortableTable2.Columns.Add("Лучший сценарий", 175);
			TrackTable41(sortableTable2, "skills");
			bool flag = p.Position == "Вратарь";
			ListViewGroup listViewGroup = sortableTable2.Groups.Add("size", "Телосложение"+(TesterView21.Enabled?" · "+p.BodyHistory9():""));
			sortableTable2.Items.Add(new ListViewItem(new string[4]
			{
				"Рост",
				p.HeightCm + " см",
				"—",
				"—"
			}, listViewGroup));
			sortableTable2.Items.Add(new ListViewItem(new string[4]
			{
				"Вес",
				p.WeightKg.ToString("0.#") + " кг",
				"—",
				"—"
			}, listViewGroup));
			var card = game.View31(p);

			foreach (var group in flag ? SkillGuideV2.Net : SkillGuideV2.Field)
			{
				var section = sortableTable2.Groups.Add(group[0].Group, group[0].Group);
				foreach (var skill in group)
				{
					string visibleSkill = card.Skills[skill.Key];
					string Forecast(bool peak) => game.Scenario8(p,skill.Key,visibleSkill,peak);
					sortableTable2.Items.Add(new ListViewItem(new[] {
						skill.Name, visibleSkill, Forecast(false), Forecast(true)
					}, section));
				}
			}
			TextBox textBox = new TextBox();
			textBox.ReadOnly = true;
			textBox.Multiline = true;
			textBox.ScrollBars = ScrollBars.Vertical;
			textBox.Dock = DockStyle.Bottom;
			textBox.Height = 151;
			textBox.Text = (p.Team == game.Club ? Outlook8.Basis(game,p) + "\r\n" + game.Notes33(p) + "\r\n" : "") + (p.Team!=game.Club ? (game.ForecastV2(p)+" · Оценка скаута может измениться.") : TesterView21.Enabled?PlayerModel.Report(p):"");
			textBox.BackColor = Color.White;
			TextBox value = textBox;
			form2.Controls.Add(sortableTable2);
			form2.Controls.Add(value);
			ShowDesk(form2);
		}

		private void OpenProfile(Player player, Form owner = null)
		{
			if (player==null || game==null) return;
			string title36=player.Name+" · Стили и условия";
			if(FocusPlayerDesk42(title36,player))return;
			Form dialog = new Form
			{
				Text = title36, Name="PlayerProfile36", Tag=player.Id,
				Font = Font,
				MinimumSize = new Size(440, 330),
				Size = new Size(Math.Min(base.Width, 790), Math.Min(base.Height, 550)),
				StartPosition = FormStartPosition.CenterParent
			};
			TextBox body = new TextBox
			{
				ReadOnly = true,
				Multiline = true,
				Dock = DockStyle.Fill,
				ScrollBars = ScrollBars.Vertical,
				BackColor = Color.White
			};
			var content = new ProfilePositions(body,player.Id);
			Button team = new Button
			{
				Dock = DockStyle.Top,
				Height = 34
			};
			team.Click += delegate
			{
				if (player.Team >= 0)
				{
					OpenClub(player.Team, dialog);
				}
			};
			Action action = delegate
			{
				team.Visible = player.Team >= 0;
				team.Text = ((player.Team < 0) ? "" : ("Карточка клуба · " + Hockey.Clubs[player.Team]));
                var profile=Projection.Inspectable36(game,game.Club,player.Id)==player
                    ? Projection.PlayerCard231(game,player) : null;
                if(profile==null)
                {
                    UpdatePositions(content.Map,player);
                    profile=game.View31(player);
                    profile.Stats23=game.CurrentStats36(player);
                    profile.Notes231=Projection.ProfileNotes(game,player,profile);
                }
                else content.Map.SetVisible(profile,player.Position);
                content.Present(PlayerHeading41(player),CardText(player,profile)+"\r\n"+SportPresentation231.Details(profile));
			};
			action();
			var top41=new TableLayoutPanel{Dock=DockStyle.Top,Height=40,RowCount=1,ColumnCount=2,Padding=Padding.Empty,Margin=Padding.Empty};
            top41.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));
            top41.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
            team.Dock=DockStyle.Fill;
            var price41=new Button{Text="Цена и контракт",Dock=DockStyle.Fill,BackColor=Color.FromArgb(229,240,250),FlatStyle=FlatStyle.Flat};
            SportPresentation231.BindContract(price41,body);
            top41.Controls.Add(team,0,0);top41.Controls.Add(price41,1,0);
            var seasons51=new Button{Text="Статистика по сезонам",Name="PlayerSeasons51"};
            seasons51.Click+=(s,e)=>OpenPlayerHistory(player);
            var history=new Button{Text="Карьера и награды"};
            history.Click+=(s,e)=>HistoryWindow5(2,id:player.Id);
            var skills=new Button{Text="Характеристики"};
            skills.Click+=(s,e)=>OpenAttributes(player);
            var more=new Button{Text="Действия ▾",Name="PlayerMenu36"};
            more.Click+=(s,e)=>ShowActions42(more,new Point(0,more.Height),player.Id);
            var actions=new List<Button>{skills,seasons51,history};
            if(CoachLink9(player) is Button mentorLink)actions.Add(mentorLink);
            if(player.Team==game.Club && !player.Retired && !player.JuniorRights && !player.Relief &&
                (game.Players.Contains(player)||game.Farm.Contains(player)))
            {
                var renewal=new Button{ForeColor=Color.White};
                renewal.Click+=(s,e)=>OpenRenewal41(player);
                Action state=()=>{
                    renewal.Text=player.NextWage41>0?"Условия продления":"Продлить контракт";
                    renewal.Enabled=player.Team==game.Club && !player.Retired &&
                        (player.NextWage41>0 || (Projection.Actions82(game,player)&PlayerOptions231.Renew)!=0);
                };
                state();action+=state;
                actions.Add(renewal);
            }
            if((Projection.Actions82(game,player)&PlayerOptions231.Scout)!=0)
                AddProfileScoutV2(player,actions,ref action);
            actions.Add(more);
            SetupProfileWindow(dialog,content,top41,actions.ToArray());
			body.Select(0, 0);
			ShowDesk(dialog, action);
		}

		private static void SetupTable(ListView list)
		{
			list.View = View.Details;
			list.FullRowSelect = true;
			list.HideSelection = false;
			list.MultiSelect = false;
		}

		private void Mark(Player p)
		{
			if (p != null)
			{
                Decide231(NewOrder231("watch",p,confirm:!game.Watchlist.Contains(p.Id)));
			}
		}

		private string MarkCaption(Player p)
		{
			if (p == null || !game.Watchlist.Contains(p.Id))
			{
				return "В список интересов";
			}
			return "Убрать из интересов";
		}

		private void RefreshShortlist()
        {
            if(game==null)return;
            var prev=ShortlistPlayer;
            bool reportsOnly=shortlistMode.SelectedIndex==1;
            var byPlayer=game.Reports.Where(r=>Projection.PrivateReport9(game,r)).ToLookup(r=>r.PlayerId);
            IEnumerable<string> ids=reportsOnly?byPlayer.Select(group=>group.Key):game.Watchlist.AsEnumerable();
            if(shortlistMode.SelectedIndex>=2)
                ids=game.Favorites26.Where(f=>shortlistMode.SelectedIndex==2 || f.Unread).Select(f=>f.Id);
            string filter=nameFilter.Text.Trim();
            shortlist.BeginUpdate();
            shortlist.Items.Clear();
            foreach(var player in ids.Select(id=>game.ScoutTarget36(id)).Where(p=>p!=null && !p.Retired &&
                p.Name.IndexOf(filter,StringComparison.CurrentCultureIgnoreCase)>=0).OrderBy(p=>p.Name))
            {
                var history=byPlayer[player.Id];
                var report=history.Where(r=>game.LocalReportV2(r,player)).OrderByDescending(r=>r.ReadyDay).FirstOrDefault();
                if(reportsOnly && report==null)continue;
                var job=history.FirstOrDefault(r=>r.ReadyDay>game.Day);
                string status=!reportsOnly && job!=null?(job.StartedDay>game.Day?"Очередь":"К "+game.DateOf(job.ReadyDay)):
                    report!=null?"Готов "+game.DateOf(report.ReadyDay):"Без задания";
                var star=game.Star26(player.Id);
                int price=star==null?0:game.Observe26(player).Price;
                var row=ScoutRowV2(shortlist,player,player.Name,game.ClubNameV2(player).Split('·')[0].Trim(),status,
                    star==null?"☆":"★",game.Rating36(player),price>0?price+" млн ₽":"—");
                if(star?.Unread==true){row.BackColor=Color.FromArgb(224,243,239);row.SubItems[2].Text="● Новое";}
                row.Selected=player==prev;
            }
            if(shortlist.Items.Count>0 && !shortlist.Items.Cast<ListViewItem>().Any(item=>item.Selected))
                shortlist.Items[0].Selected=true;
            shortlist.EndUpdate();
            shortlistNote.Text=shortlist.Items.Count>0?"В списке · "+shortlist.Items.Count+"     ★ "+game.Favorites26.Count+
                "     С изменениями · "+game.Favorites26.Count(f=>f.Unread)+"     Нажмите звезду рядом с фамилией, чтобы изменить отметку.":
                filter.Length>0?"По вашему запросу никого не найдено.":
                shortlistMode.SelectedIndex==3?"Все изменения просмотрены.":
                shortlistMode.SelectedIndex==2?"Нажмите ☆ в списке интересов или выберите «В избранное» в меню хоккеиста.":
                reportsOnly?"Здесь появятся хоккеисты с завершёнными отчётами.":"Добавьте хоккеиста в наблюдение из меню по правой кнопке.";
            ShowShortlistPlayer();
        }

        private void ShowShortlistPlayer()
        {
            var p=ShortlistPlayer;
            shortOffer.Enabled=p!=null && OfferIssue36(p)==null;
            shortlistProfile.Enabled=p!=null;
            shortlistAssign.Enabled=p!=null && Projection.Actions82(game,p).HasFlag(PlayerOptions231.Scout);
            shortlistInterest.Enabled=p!=null && (shortlistAssign.Enabled || game.Watchlist.Contains(p.Id));
            shortlistInterest.Text=MarkCaption(p);
            var header26=StarDetails26(p);
            if(p==null){reportBody.Clear();return;}
            var notes=game.Reports.Where(r=>Projection.PrivateReport9(game,r) && game.LocalReportV2(r,p)).OrderByDescending(r=>r.ReadyDay)
                .Select(r=>"Отчёт от "+game.DateOf(r.ReadyDay)+" · "+r.Author+"\r\n"+
                    Projection.ReportNote9(game,r)).ToList();
            var job=game.PendingV2(p);
            if(job!=null && shortlistMode.SelectedIndex!=1)
                notes.Insert(0,job.Author+" · "+(job.StartedDay>game.Day?"В очереди до "+game.DateOf(job.StartedDay):"В работе")+
                    " · Отчёт к "+game.DateOf(job.ReadyDay)+(job.PreliminaryTerms==null?"":"\r\nПредварительные условия\r\n"+job.PreliminaryTerms));
            reportBody.Text=header26+"\r\n\r\n"+(notes.Count==0?"Отчётов пока нет.":string.Join("\r\n\r\n",notes));
        }

		private void ShowScout()
        {
            if(game==null)return;
            var scout=CurrentScout;
            if(scoutTarget!=null && (scoutTarget.Relief || scoutTarget.Retired ||
                game.ScoutTarget36(scoutTarget.Id)!=scoutTarget))scoutTarget=null;
            scoutDetails.Text=scout==null?"В штате нет скаутов. Откройте рынок и выберите специалиста.":
                ScoutPlanV2.Grade(scout)+"   ·   "+scout.Specialty36+"\r\n"+
                "Задания "+game.Queued36(scout)+"/"+ScoutProfile.QueueLimit36+"   ·   Договор до "+
                game.DateOf(game.EmployedThrough(scout))+"   ·   Оклад "+game.ScoutMoney36(scout.Price)+" в год";
            targetName.Text=scoutTarget==null?"":"Кандидат на наблюдение\r\n"+scoutTarget.Name;
            assign.Enabled=scoutTarget!=null;
            taskDetails.Text="В карточке хоккеиста нажмите «Назначить скаута». На рынке выберите «Выбрать скаута».";
            if(scoutTarget!=null)
            {
                var job=game.PendingV2(scoutTarget);
                taskDetails.Text=job==null?"Сравните специалистов, сроки и точность обычного и углублённого анализа.":
                    job.Author+"   ·   "+(job.StartedDay>game.Day?"В очереди до "+game.DateOf(job.StartedDay):"В работе")+
                    "   ·   Отчёт к "+game.DateOf(job.ReadyDay);
            }
            var previous=SelectedFrom(assignments);
            assignments.BeginUpdate();
            assignments.Items.Clear();
            int queued=0;
            foreach(var r in game.Reports.Where(x=>x.ReadyDay>game.Day && Projection.PrivateReport9(game,x)).OrderBy(x=>x.ReadyDay))
            {
                var player=game.ScoutTarget36(r.PlayerId);
                if(player==null)continue;
                bool waiting=r.StartedDay>game.Day;
                if(waiting)queued++;
                var row=ScoutRowV2(assignments,player,player.Name,r.Author,
                    waiting?"Очередь":"В работе",game.DateOf(r.ReadyDay),(r.ReadyDay-game.Day)+" дн.");
                row.Selected=player==previous;
            }
            assignments.EndUpdate();
            var chosen=SelectedFrom(assignments)??scoutTarget;
            scoutOffer.Enabled=chosen!=null && OfferIssue36(chosen)==null;
            activeTitle.Text=assignments.Items.Count==0?"Сейчас никто не находится под наблюдением.":
                "В работе "+(assignments.Items.Count-queued)+"   ·   В очереди "+queued;
        }

		private static Player SelectedFrom(ListView list)
		{
			if (list.SelectedItems.Count != 0)
			{
				return (Player)list.SelectedItems[0].Tag;
			}
			return null;
		}

        private string AnswerFor(ClubMessage m)=>Projection.Replies23(m).FirstOrDefault()??"Принято к сведению";

		private void ShowLetter()
		{
			ClubMessage selectedLetter = SelectedLetter;
			MarkSeen(selectedLetter);
			if (answer != null)
			{
				answer.Enabled = selectedLetter != null && string.IsNullOrEmpty(selectedLetter.Resolution);
				bool flag = selectedLetter != null && answer.Enabled && selectedLetter.Subject == "Предложение обмена";
				Button button = decline;
				counter.Visible = flag && selectedLetter.Package42 == null;
				button.Visible = flag;
				bool flag3 = selectedLetter != null && answer.Enabled && (game.IsRequest62(selectedLetter) || selectedLetter.Subject == "Обещанная роль" || selectedLetter.Subject == "Разговор о работе с тренером");
				response.Visible = flag3;
				if (flag3)
				{
					response.Items.Clear();
					response.Items.AddRange(Projection.Replies23(selectedLetter));
					response.SelectedIndex = 0;
				}
				answer.Text = selectedLetter?.Staff64!=null ? (answer.Enabled?"Обсудить":"Закрыто") : (flag ? (selectedLetter.Package42==null ? "Принять обмен" : "Обсудить пакет") : (flag3 ? "Ответить" : ((selectedLetter == null) ? "Принять к сведению" : AnswerFor(selectedLetter))));
				SetLinkedText(letterBody, (selectedLetter == null) ? "Нет выбранного обращения." : (selectedLetter.Sender + "\r\n" + selectedLetter.Subject + "\r\n\r\n" + selectedLetter.Body + (string.IsNullOrEmpty(selectedLetter.Resolution) ? "" : ("\r\n\r\n" + (selectedLetter.Staff64==null?"Ваш ответ: ":"") + selectedLetter.Resolution))), selectedLetter != null, selectedLetter);
			}
		}

		private void ShowNews()
		{
			if (game != null && newsDay.SelectedIndex >= 0)
			{
				ShowNewsResults(game.Day - newsDay.SelectedIndex);
				string[] array = (from n in game.News
					where n.Day == game.Day - newsDay.SelectedIndex
					select "•  " + n.Text).Reverse().ToArray();
				SetLinkedText(journal, (array.Length == 0) ? "Событий за этот день пока нет." : string.Join("\r\n\r\n", array));
			}
		}

		private void ShowRosterCard()
		{
			Player player = SelectedFrom(roster);
			ShowPortrait(player);
			UpdatePositions(rosterMap, player);
			rosterCard.Text = ((player == null) ? "Выберите хоккеиста." : ("№" + player.Jersey + " · " + CardText(player) + "\r\n"+(Nhl82.Is(player.Team)?"":game.MarketSummary(player)+"\r\n")+"Усталость " + player.Fatigue.ToString("F0") + "/100 · " + Career.FormNames[player.FormTier()] + "\r\n" + player.JetLagText() + "\r\nНастроение " + player.Morale.ToString("F1") + "/100\r\n" + game.CurrentStats36(player) + "\r\n" + game.ObservationSummary(player) + "\r\n" + game.RoleCard42(player) + (game.Listed42(player)?(game.Ad87(player)?.Sale==true?"\r\nНа продаже до ":"\r\nНа обмене до ")+game.DateOf(player.ListedUntil42-1):"")));
		}

		private void LoadClub31(int idx)
		{
			string text = Latest(idx);
			string path = text ?? savePath(idx);
			string path2 = text ?? ((previousSave == null) ? null : previousSave(idx));
			Career career = (File.Exists(path2) ? Saves.Read(path2) : Career.NewOffice31(idx,solo73:true));
			if (!File.Exists(path))
			{
				Saves.Write(career, path);
			}
			Activate(career, path);
		}

		private void OpenCareer(int idx)
		{
			try
			{
				LoadClub31(idx);
			}
			catch (Exception ex)
			{
				Desk14.Note(this, ex.Message, "Не удалось открыть карьеру");
				if (game == null)
				{
					Activate(Career.NewOffice31(idx,solo73:true), NewSlot(idx, false));
					return;
				}
				refreshing = true;
				club.SelectedIndex = game.Club;
				refreshing = false;
			}
		}

		private string Change(Func<string> action)
		{
			if(!Writable14())return Busy14;
			string id = ((Selected == null) ? null : Selected.Id);
			string text = action();
			game.TrackOffice();
			try
			{
				Saves.Write(game, activeSave);
			}
			catch (Exception ex)
			{
				Desk14.Note(this, "Сохранение не удалось: " + ex.Message);
			}
			Sync14(id);
			if (!string.IsNullOrEmpty(text))
			{
				reply.Text = text;
			}
			return text;
		}

		private void RefreshAll(string id)
		{
			LinkAwards();
			refreshing = true;
			Text = game.OfficeTitle11+"   /   "+SlotName(game);
			header.Text = game.Date.ToString("dd.MM.yyyy");
			RefreshAgenda();
			if (lastClub != game.Club)
			{
				lineReply.Text = "";
				ResetMarket();
				positionFilter.SelectedIndex = 0;
                healthy21.Checked=false;
				scoutTarget = null;
				nameFilter.Clear();
				shortlistMode.SelectedIndex = 0;
				scoutReply.Text = "";
			}
			RefreshEmployed();
			Adapt82();
            worldMarket85.Visible=game.HasNhl82;
			finances.Text = Nhl82.Is(game.Club)?game.BudgetHeadline82():(game.Lower7(game.Club)?"Свободно на оклады  ":"Запас до потолка  ") + (game.Cap73(game.Club) - game.Payroll(game.Club)) + " млн ₽\r\nБюджет  " + Rubles(game.Money(game.Club));
			string text = ((lastClub == game.Club && SelectedFrom(roster) != null) ? SelectedFrom(roster).Id : null);
			quotaButton.Text=game.QuotaApplies64(game.Club)?"Легионеры":"Страны";
            roster.BeginUpdate();
			ClearRosterRows();
			foreach (Player p in from player2 in game.Players
				where player2.Team == game.Club && (!healthy21.Checked || player2.ReturnDay<=game.Day) && (positionFilter.SelectedIndex == 0 || player2.Position == positionFilter.Text)
				orderby game.Mid36(player2) descending, player2.Name
				select player2)
			{
				bool flag = p.ReturnDay > game.Day;
				Injury injury = (flag ? game.Injuries.LastOrDefault((Injury x) => x.PlayerId == p.Id && x.ReturnDay == p.ReturnDay) : null);
				ListViewItem listViewItem = new ListViewItem(new string[10]
				{
					p.Name,
					game.CountsAt64(game.Club,p) ? "Легионер" : "",
					flag ? ("≈ " + game.Return63(p)) : "Готов",
					(!flag) ? "—" : ((injury == null) ? "Повреждение" : injury.Description),
					p.Jersey.ToString(),
					p.Position,
					game.Rating36(p),
					game.FamiliarityText(p, game.Style),
					game.RosterPay14(p),
					game.Listed42(p)?(game.Ad87(p)?.Sale==true?"На продаже":"На обмене"):"—"
                });
				if (game.CountsAt64(game.Club,p))
				{
					listViewItem.UseItemStyleForSubItems = false;
					listViewItem.SubItems[1].ForeColor = Color.FromArgb(0, 83, 104);
					listViewItem.SubItems[1].BackColor = Color.FromArgb(211, 240, 244);
				}
				if (flag)
				{
					listViewItem.UseItemStyleForSubItems = false;
					ListViewItem.ListViewSubItem listViewSubItem = listViewItem.SubItems[2];
					Color foreColor = (listViewItem.SubItems[3].ForeColor = Color.Firebrick);
					listViewSubItem.ForeColor = foreColor;
					listViewItem.ToolTipText = listViewItem.SubItems[3].Text + " · ожидаемый допуск " + game.Return63(p);
				}
				listViewItem.Tag = p;
				if (Nhl82.Is(p.Team)) listViewItem.ToolTipText=(listViewItem.ToolTipText+"\r\n"+game.PackageText41(p)).Trim();
				AddPlayerInfo41(listViewItem, p);
				roster.Items.Add(listViewItem);
				if (p.Id == text)
				{
					listViewItem.Selected = true;
				}
			}
			if (roster.Items.Count > 0 && !roster.Items.Cast<ListViewItem>().Any((ListViewItem i) => i.Selected))
			{
				roster.Items[0].Selected = true;
			}
			roster.EndUpdate();
			MatchSelection matchSelection = game.ClubSelection();
			Player player = SelectedFrom(lines);
			lines.BeginUpdate();
			lines.Items.Clear();
			var assignments42=game.LineRoles42(matchSelection);
			string[] array = new string[3] { "Нападающий", "Защитник", "Вратарь" };
			foreach (string text2 in array)
			{
				int num2 = 0;
				foreach (Player item in game.DepthChart(text2, matchSelection))
				{
					string text3 = ((!matchSelection.All.Contains(item)) ? "Резерв" : ((text2 == "Нападающий") ? ("Тройка " + (num2 / 3 + 1) + " · " + (num2 % 3 + 1)) : ((text2 == "Защитник") ? ("Пара " + (num2 / 2 + 1) + " · " + (num2 % 2 + 1)) : ("Вратарь № " + (num2 + 1)))));
					ListViewItem listViewItem2 = new ListViewItem(new string[5]
					{
						text3,
						item.Name,
						PositionLabel(item),
						game.FamiliarityText(item, game.Style),
						assignments42.TryGetValue(item.Id,out var role42) ? role42.Title+(item.Order42(0)!=null?" •":"") : (item.Order42(0)!=null ? Tactic42.Find(item.Position,item.Order42(0)).Title+" •" : "Резерв")
					});
					listViewItem2.Tag = item;
					ListViewItem listViewItem3 = listViewItem2;
					listViewItem3.UseItemStyleForSubItems = false;
					listViewItem3.SubItems[1].ForeColor = blue;
					listViewItem3.SubItems[1].Font = LinkFont(lines.Font);
					lines.Items.Add(listViewItem3);
					if (player == item)
					{
						listViewItem3.Selected = true;
					}
					num2++;
				}
			}
			lines.EndUpdate();
            lineReply.Text = string.Join("\r\n", new[]{ game.LineStatus(false, matchSelection), game.LineStatus(true, matchSelection) }.Where(s => s.Length > 0));
            DescribeSelection();
			ResetPreview();
			rosterNote.Text = Hockey.Clubs[game.Club] + " · " + game.Players.Count((Player player2) => player2.Team == game.Club) + " игроков · показано " + roster.Items.Count + (Nhl82.Is(game.Club)?"\r\n"+Nhl82.Division(game.Club)+"   ·   "+game.HeadName(game.Club):"\r\n" + (game.QuotaApplies64(game.Club)?"Легионеры · ":"") + QuotaText(matchSelection));
            rows21.Clear();
            sorted21=null;
            pendingMarket21=pages.SelectedTab!=pages.TabPages[1];
            if(pendingMarket21)
            {
                if(id!=null || pendingSelection21==null || marketCareer21!=game)pendingSelection21=id;
                players.Items.Clear();
            }
            else FillMarket(id);
            marketCareer21=game;
			style.SelectedIndex = game.Style;
			staff.Text = "Главный тренер: " + game.HeadName(game.Club) + "\r\nТекущий стиль: " + Hockey.Styles[game.Style] + "\r\n" + string.Join("\r\n", Hockey.Styles.Select((string st, int i) => st + "   " + game.HeadStyle(game.Club, i) + "/100   ·   " + Hockey.StyleDetails[i]).ToArray()) + "\r\nГибкость " + game.HeadFlex(game.Club) + " · Общение с составом " + game.HeadCommunication(game.Club) + ". Общение и доверие состава влияют на исполнение тактики.";
			CoachCard coachCard = game.HeadCard(game.Club);
			if (coachCard != null)
			{
				Label label = staff;
				label.Text = label.Text + "\r\n" + coachCard.Groups;
			}
			staff.Text += "\r\nГлавный тренер выбирает звенья и момент смены вратаря. Владение стилем влияет и на атаку, и на оборону.";
			staff.Text+="\r\nЦель в регулярном чемпионате — место не ниже "+Career.ProfileFor(game.Club).Target+
                ". Задачи правления — в «Договорах», развитие тренеров — в «Карьерах».";
            staffRoles.Text = game.StaffRoles41();
			ClubMessage selectedLetter = SelectedLetter;
			letters.BeginUpdate();
			letters.Items.Clear();
			foreach (ClubMessage item2 in from x in game.Inbox.AsEnumerable().Reverse().OrderByDescending(l=>l.Day)
				where mailCategory.SelectedIndex <= 0 || MailCategory(x) == mailCategory.SelectedIndex
				select x)
			{
				DateTime dateTime = game.Date.AddDays(item2.Day - game.Day);
				ListViewItem listViewItem4 = new ListViewItem(new string[4]
				{
					dateTime.ToString("dd.MM"),
					item2.Sender,
					item2.Subject,
					(!item2.Seen) ? "Новое" : (string.IsNullOrEmpty(item2.Resolution) ? "Прочитано" : "Отвечено")
				});
				listViewItem4.Tag = item2;
				if (!item2.Seen)
				{
					listViewItem4.ForeColor = Color.Teal;
				}
				letters.Items.Add(listViewItem4);
				if (item2 == selectedLetter)
				{
					listViewItem4.Selected = true;
				}
			}
			if (letters.Items.Count > 0 && !letters.Items.Cast<ListViewItem>().Any((ListViewItem i) => i.Selected))
			{
				letters.Items[0].Selected = true;
			}
			letters.EndUpdate();
			CountUnread();
			if (lastDay != game.Day || lastClub != game.Club)
			{
				scoutReply.Text = "";
                string oldDate=lastClub==game.Club && newsDay.SelectedIndex>0?newsDay.Text:null;
				newsDay.BeginUpdate();
				newsDay.Items.Clear();
				for (int num3 = 0; num3 <= game.Day; num3++)
				{
					newsDay.Items.Add(game.Date.AddDays(-num3).ToString("dd.MM.yyyy"));
				}
				newsDay.SelectedIndex = oldDate==null?0:Math.Max(0,newsDay.Items.IndexOf(oldDate));
				newsDay.EndUpdate();
			}
			lastDay = game.Day;
			lastClub = game.Club;
			refreshing = false;
			if (Selected == null || Selected.Id != id)
			{
				Defaults();
			}
			ShowRosterCard();
			ShowLetter();
			ShowNews();
			Details();
			ShowScout();
			RefreshShortlist();
			ShowPractice();
			ApplyOfficeTools();
            FillStatistics21();
			RenderEconomy();
		}

        readonly Dictionary<Player,ListViewItem> rows21=new Dictionary<Player,ListViewItem>();
        Player[] sorted21;
        int system21;
        bool pendingMarket21;
        string pendingSelection21;
        Career marketCareer21;

		private void FillMarket(string id)
		{
            if(pendingMarket21 && id==null)id=pendingSelection21;
            pendingSelection21=null;
            pendingMarket21=false;
            if(sorted21==null)
            {
                var offers=new HashSet<string>(game.AgentOffers.Where(o=>o.Club==game.Club).Select(o=>o.PlayerId));
                sorted21=(from p in game.Players
                    where !p.Retired && p.Team!=game.Club && (game.Domestic82(game.Club,p) || game.OnInternationalMarket85(p,game.Club))
                    orderby offers.Contains(p.Id) descending, p.Team>=0?1:0, game.Mid36(p) descending, p.Name
                    select p).ToArray();
            }
            int system=marketStyle.SelectedIndex>0?marketStyle.SelectedIndex-1:game.Style;
            if(system!=system21) { rows21.Clear(); system21=system; }
            int pool=pool73.SelectedIndex,team=filterClub73.SelectedIndex-1;
            var matches=new List<ListViewItem>();
            ListViewItem chosen=null;
			foreach (Player item in MarketSearch.Filter(sorted21.Where(p=>Show73(p,pool,team)),marketQuery.Text))
			{
				if (marketPosition.SelectedIndex > 0 && item.Position != marketPosition.Text)
				{
					continue;
				}
				if (marketStyle.SelectedIndex > 0 && !game.MeetsStyle(item, system, (int)minFit.Value))
				{
					continue;
				}
				string text = "—";
				if (MeasureFilter)
				{
					decimal num = ((marketSkill.Text == "Рост, см") ? ((decimal)item.HeightCm) : ((decimal)Math.Round(item.WeightKg, 1)));
					if (num < minSkill.Value || num > maxSkill.Value)
					{
						continue;
					}
					text = num.ToString("0.#");
				}
				else if (marketSkill.SelectedIndex > 0)
				{
					// Use precisely the same visible range as the 24/17 profile.
					var skill=Skills31.For(item.Position=="Вратарь").FirstOrDefault(d=>d.Name==marketSkill.Text);
					if(skill==null)continue;
					int[] array = SkillGuideV2.Band(game.View31(item).Skills[skill.Key]);
					if (array == null || (decimal)array[0] < minSkill.Value || (decimal)array[1] > maxSkill.Value)
					{
						continue;
					}
					text = array[0] + "–" + array[1];
				}
                if(!rows21.TryGetValue(item,out var row))
                {
                    row=new ListViewItem(new[]{
                        item.Name,
                        item.Team<0?"Своб. агент":(game.ListedByAi62(item)?game.AiTag19(item)+" · ":"")+Hockey.Clubs[item.Team],
                        PositionLabel(item),game.PublicRating82(item),game.VisibleFit(item,system),text
                    }) { Tag=item };
                    AddPlayerInfo41(row,item);
                    row.SubItems.Add(game.MarketPay14(item));
                    rows21.Add(item,row);
                }
                else if(row.SubItems[5].Text!=text)row.SubItems[5].Text=text;
                matches.Add(row);
                if(item.Id==id)chosen=row;
			}
            // An unchanged filter must not detach thousands of native rows.
            bool same=players.Items.Count==matches.Count;
            for(int i=0;same && i<matches.Count;i++)same=ReferenceEquals(players.Items[i],matches[i]);
            if(!same)
            {
                players.BeginUpdate();
                try
                {
                    players.Items.Clear();
                    foreach(var row in matches)row.Selected=false;
                    players.Items.AddRange(matches.ToArray());
                }
                finally { players.EndUpdate(); }
            }
            if(matches.Count!=0)(chosen??matches[0]).Selected=true;
			players.Columns[5].Text = (MeasureFilter ? "Фильтр" : "Оценка");
			filterSummary.Text = "Найдено: " + players.Items.Count + " · " + (MeasureFilter ? (marketSkill.Text + " · от " + minSkill.Value + " до " + maxSkill.Value) : ((marketSkill.SelectedIndex > 0) ? "Весь интервал оценки внутри заданных границ." : ("Совместимость: " + Hockey.Styles[(marketStyle.SelectedIndex > 0) ? (marketStyle.SelectedIndex - 1) : game.Style] + ".")));
		}

		private void Defaults()
		{
			Player p = Selected;
			if (p != null)
			{

				wage.Value = Math.Min(wage.Maximum, ((p.Team < 0 || game.PrivatePay41(p)) ? 10 : p.Wage));
				years.Value = 2m;
				role.SelectedIndex = 1;
				fee.Value = 0m;
				Talk talk = game.Talks.FirstOrDefault((Talk a) => a.PlayerId == p.Id);
				AgentOffer agentOffer = game.AgentOffers.FirstOrDefault((AgentOffer a) => a.PlayerId == p.Id && a.Club == game.Club);
				if (talk != null && talk.PreviousYears > 0 && talk.Seller == p.Team)
				{
					wage.Value = Math.Min(wage.Maximum, talk.PreviousWage);
					years.Value = talk.PreviousYears;
					role.SelectedIndex = talk.PreviousRole;
					fee.Value = Math.Min(fee.Maximum, talk.PreviousFee);

				}
				else if (agentOffer != null)
				{
					wage.Value = Math.Min(wage.Maximum, agentOffer.Wage);
					years.Value = agentOffer.Years;
					role.SelectedIndex = agentOffer.Role;

				}
				reply.Text = ((talk == null) ? "" : talk.LastReply);
			}
		}

		private string CardText(Player p,CardInfo card36=null)
		{
			var visible = card36??game.View31(p);
			string status = p.Team == game.Club ? game.HealthText(p) : game.ConditionV2(p);
			string age = game.OwnNow27(p)?"":game.IntelNote9(game.Club,p) + "\r\n";
            if(TesterView21.Enabled)age+=p.BirthOrigin21()+"\r\n";
			string club = p.InSystem ? game.ClubNameV2(p) : game.World73 ? game.Card73(p) : "";
			return PlayerHeading41(p) + "\r\n" + (club.Length>0 ? club + "\r\n" : "") +
				SkillGuideV2.Positions(visible) + "  ·  " + Visible31.Hand(visible,p.Position=="Вратарь") + "\r\n" +
				visible.Observed + "\r\n" + ForeignNote(p) + "\r\n" + status + "\r\n" + age +
				(game.OwnNow27(p)?"":"Прогноз развития · ") + game.Potential(p) + "\r\n" +
				SkillGuideV2.Digest(visible, p.Position == "Вратарь") + "\r\n" +
				(p.InSystem ? (((p.WaiverUntil > 0) ? ("Список отказов до " + game.DateOf(p.WaiverUntil)) : (p.JuniorRights ? "Права клуба" : p.Kind)) + "\r\n") : (p.Relief ? "Экстренный вызов из резерва\r\n" : "")) + (p.Retired ? "Завершил карьеру." : ((p.Team < 0) ? ("Свободный агент. Приоритет — " + Career.PlayerPriority(p) + ".") : game.DealText41(p))) + (p.Team==game.Club?"\r\n"+game.StaffImpact41(p):"");
		}

		private void Details()
		{
			Player p = Selected;
			interest.Enabled = p != null;
			interest.Text = MarkCaption(p);
			if (p == null)
			{
				card.Text = "Нет игроков с такими условиями поиска."+(game.HasNhl82?
                    "\r\nДля поиска между НХЛ и российскими лигами откройте «Международный рынок».":"");
				terms.Text = "Измените условия поиска или нажмите «Сбросить».";
                wage.Enabled=years.Enabled=role.Enabled=fee.Enabled=false;
                send.Text="Сделать предложение";
                send.Enabled = false;
				return;
			}
			card.Text = CardText(p)+"\r\n"+(p.Team==game.Club ? (Nhl82.Is(p.Team)?"":game.MarketSummary(p)) : game.ScoutMoney41(p,game.Best(p)?.Span ?? 22));
            if(game.HasNhl82 && !game.Domestic82(game.Club,p))
            {
                wage.Enabled=years.Enabled=role.Enabled=fee.Enabled=false;
                send.Text=DealCaption36(p);
                send.Enabled=OfferIssue36(p)==null;
                Preview();
                return;
            }
			NumericUpDown numericUpDown2 = wage;
			NumericUpDown numericUpDown3 = years;
			send.Text=Nhl82.Is(p.Team)?"Предложить обмен НХЛ":"Сделать предложение";
            bool flag = (role.Enabled = !Nhl82.Is(p.Team) && !p.Retired && p.Team != game.Club);
			bool flag3 = (numericUpDown3.Enabled = flag);
			numericUpDown2.Enabled = flag3;
			fee.Enabled = !Nhl82.Is(p.Team) && p.Team >= 0 && !p.Retired && p.Team != game.Club;
			send.Enabled=OfferIssue36(p)==null;
            if(ExchangeOnly87(p))
            {
                send.Text="Предложить обмен";
                wage.Enabled=years.Enabled=role.Enabled=fee.Enabled=false;
            }
			Preview();
		}

		private void Preview()
		{
			if (game == null || refreshing)
			{
				return;
			}
			Player selected = Selected;
			if (selected == null || selected.Team == game.Club)
			{
				terms.Text = selected==null?"Выберите хоккеиста на рынке.":"Игрок уже в вашем клубе. Для нового договора откройте «Мой состав» → «Продлить».";
				return;
			}
            if(OfferIssue36(selected) is string issue){terms.Text=issue;return;}
            if(game.HasNhl82 && !game.Domestic82(game.Club,selected))
            {
                terms.Text="Проверьте права, договор и условия в международных переговорах.";
                return;
            }
			if(ExchangeOnly87(selected)){terms.Text="Возможен только обмен. Выберите игроков и проверьте условия обеих сторон.";return;}
            if(game.Block87(selected,game.Club) is string restriction){terms.Text=restriction;return;}
            if(Nhl82.Is(selected.Team)){terms.Text="Обмен игроками с сохранением договоров. Доплата за переход не предусмотрена.";return;}
            if(game.Desk73(selected.Team,game.Club)){terms.Text=game.Card73(selected)+"\r\nУсловия и обмен можно обсудить через «Рынок лиг».";return;}
			string text = game.OfferStatus(selected);
            if (role.SelectedIndex<0) return;
            int amount=(int)wage.Value, duration=(int)years.Value;
            var draft=Contract231(selected,"offer",amount,duration,role.SelectedIndex,(int)fee.Value);
            terms.Text=DeskCommands231.Cost21(draft)+"\r\n"+Estimate231(draft)
                +(text.Length==0 ? "" : "\r\n"+text);
		}

		private void OpenDraft()
		{
            if(Nhl82.Is(game.Club)){OpenDraft84();return;}
			if (FocusDesk("Выпускники школы · права клуба"))
			{
				return;
			}
			Form f = new Form
			{
				Text = "Выпускники школы · права клуба",
				Font = Font,
				ClientSize = new Size(938, 385),
				MinimumSize = new Size(590, 350)
			};
			ListView grid = new ListView
			{
				View = View.Details,
				FullRowSelect = true,
				MultiSelect = false,
				HideSelection = false,
				Dock = DockStyle.Fill
			};
			grid.Columns.Add("Новичок", 190);
			grid.Columns.Add("Амплуа", 122);
			grid.Columns.Add("Возраст", 80);
			grid.Columns.Add("Уровень", 80);
			grid.Columns.Add("Источник прав", 210);
			grid.Columns.Add("Рост и вес", 195);
			Label note = new Label
			{
				Dock = DockStyle.Top,
				Height = 88,
				Padding = new Padding(12),
				BackColor = Color.AliceBlue
			};
			Button sign = new Button
			{
				Dock = DockStyle.Bottom,
				Height = 44,
				Text = "Выбрать и подписать на два сезона • 3 млн ₽ в год"
			};
			CheckBox reserve = new CheckBox
			{
				Dock = DockStyle.Bottom,
				Height = 29,
				Text = "Начать сезон в ВХЛ · отправить в свободный фарм-клуб после подписания"
			};
			f.Controls.Add(grid);
			f.Controls.Add(note);
			f.Controls.Add(reserve);
			f.Controls.Add(sign);
			Action render = delegate
			{
				string text = ((grid.SelectedItems.Count == 1) ? ((string)grid.SelectedItems[0].Tag) : null);
				bool flag = game.DraftYear == game.SeasonYear;
				int num = game.Cap73(game.Club) - game.Payroll(game.Club);
				note.Text = Career.SeasonName(game.SeasonYear) + "  •  Свободно на оклады " + num + " млн ₽\r\n" + (flag ? "Выбор сделан. Дважды щёлкните по строке, чтобы открыть профиль. Новый набор 1 августа." : "В списке до шести доступных игроков школы и резерва. Выберите одного для выпуска в основу. Двойной щелчок открывает профиль. Для обратимого вызова воспользуйтесь разделом МХЛ.");
				grid.BeginUpdate();
				grid.Items.Clear();
				foreach (Player item in flag ? (from x in game.Players.Concat(game.Farm)
					where x.Id == game.DraftPick
					select x) : game.ProspectClass())
				{
					ListViewItem listViewItem = new ListViewItem(new string[6]
					{
						item.Name,
						item.Position,
						item.DisplayAge344(game.Date).ToString(),
						game.Rating36(item),
						item.JuniorClub41 > 0 ? History5.School(item.JuniorClub41) : "Резерв клуба",
						item.MeasurementsText()
					})
					{
						Tag = item.Id
					};
					grid.Items.Add(listViewItem);
					listViewItem.Selected = item.Id == text;
				}
				reserve.Visible = !flag && game.Farms7().Any((Affiliate a) => game.FarmSlot(game.Club, a.Id));
				grid.EndUpdate();
				sign.Visible = !flag;
				sign.Enabled = num >= 3 && grid.SelectedItems.Count == 1;
			};
			grid.SelectedIndexChanged += delegate
			{
				sign.Enabled = grid.SelectedItems.Count == 1 && game.DraftYear != game.SeasonYear && game.Payroll(game.Club) + 3 <= game.Cap73(game.Club);
			};
			grid.DoubleClick += delegate
			{
				if (grid.SelectedItems.Count != 1) return;
				string id = (string)grid.SelectedItems[0].Tag;
				OpenProfile(game.FindPro(id) ?? game.Youth41.Find(p => p.Id == id), f);
			};
			sign.Click += delegate
			{
				if (grid.SelectedItems.Count == 1)
				{
					string id = (string)grid.SelectedItems[0].Tag;
					bool startInFarm = reserve.Visible && reserve.Checked;
                    Decide231(Order.Local(game,"draft",id).With(confirm:startInFarm));
				}
			};
			f.Shown += delegate
			{
				render();
			};
			ShowDesk(f, render);
		}

		private void OpenRoom(string focusId=null)
		{
			Player[] roster = (from p in game.Players
				where p.Team == game.Club
				orderby p.Name
				select p).ToArray();
			if (roster.Length == 0)
			{
				return;
			}
			Form f = new Form
			{
				Text = "Отношения в команде",
				StartPosition = FormStartPosition.CenterParent,
				ClientSize = new Size(650, 420),
				Font = Font
			};
			ComboBox select = Choice(roster.Select((Player p) => p.Name).ToArray());
			select.Dock = DockStyle.Top;
			if (focusId!=null) select.SelectedIndex=Math.Max(0,Array.FindIndex(roster,p=>p.Id==focusId));
			Label hint = new Label
			{
				Dock = DockStyle.Bottom,
				Height = 108,
				Padding = new Padding(8),
				BackColor = Color.AliceBlue
			};
			TextBox report = new TextBox
			{
				ReadOnly = true,
				Multiline = true,
				ScrollBars = ScrollBars.Vertical,
				Dock = DockStyle.Fill
			};
			Action paint = delegate
			{
				report.Text = game.RoomReport(roster[select.SelectedIndex]);
			};
			select.SelectedIndexChanged += delegate
			{
				paint();
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Bottom;
			flowLayoutPanel.Height = 46;
			flowLayoutPanel.AutoScroll = true;
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			ComboBox mentors = Choice(new string[1] { "Выбрать наставника" });
			mentors.Width = 235;
			Button assign = new Button
			{
				Text = "Назначить",
				AutoSize = true
			};
			Button stop = new Button
			{
				Text = "Снять наставника",
				AutoSize = true
			};
			Player[] options = null;
			Action choices = delegate
			{
				game.PruneMentors();
				Player p = roster[select.SelectedIndex];
				options = game.MentorOptions344(p).Where(x => game.AvailableMentor344(x,p)).ToArray();
				mentors.Items.Clear();
				mentors.Items.AddRange(options.Select((Player x) => x.Name).ToArray());
				if (options.Length > 0)
				{
					mentors.SelectedIndex = 0;
				}
				Button button = assign;
				bool enabled = (mentors.Enabled = options.Length > 0);
				button.Enabled = enabled;
				stop.Enabled = game.Mentoring.Any((Career.MentoringPair x) => x.Student == p.Id && x.Club == game.Club);
				string text = (stop.Enabled ? "«Снять наставника» завершает совместные занятия. Прогресс ученика сохраняется." : ((p.BirthYear == 0) ? "Нет года рождения." : ((game.Date.Year - p.BirthYear > 23) ? "Выберите игрока не старше 23 лет." : ((options.Length == 0) ? "Нет свободных наставников старше минимум на 8 лет." : "Выберите наставника внизу и нажмите «Назначить»."))));
				if (options.Length == 0)
				{
					mentors.Items.Add("Нет доступных кандидатов");
					mentors.SelectedIndex = 0;
				}
				hint.Text = text + "\r\nУченик до 23 лет включительно. Наставник минимум на 8 лет старше. На совместной тренировке ученик получает от +4% к прогрессу, каждые 5 занятий укрепляют отношения.";
			};
			
			assign.Click += delegate
			{
				Player p = roster[select.SelectedIndex];
				string text = Decide231(NewOrder231("mentor",p,arg:options[mentors.SelectedIndex].Id));
				choices();
				paint();
				report.AppendText("\r\n" + text);
			};
			stop.Click += delegate
			{
				RemoveMentor42(roster[select.SelectedIndex]);
				choices();
				paint();
			};
			select.SelectedIndexChanged += delegate
			{
				choices();
			};
			flowLayoutPanel2.Controls.AddRange(new Control[3] { mentors, assign, stop });
			f.MinimumSize = new Size(570, 410);
			f.Controls.Add(report);
			f.Controls.Add(hint);
			f.Controls.Add(select);
			f.Controls.Add(flowLayoutPanel2);
			choices();
			paint();
			ShowDesk(f, delegate
			{
				if (!roster.OrderBy((Player p) => p.Id).SequenceEqual(from p in game.Players
					where p.Team == game.Club
					orderby p.Id
					select p))
				{
					f.Close();
				}
				else
				{
					choices();
					paint();
				}
			});
		}

		private string Rubles(long amount)
		{
            if(game!=null && Nhl82.Is(game.Club))return (amount/1e7).ToString("N2")+" млн USD";
			return ((double)amount / 1000000.0).ToString("N2") + " млн ₽";
		}

		private void BuildEconomy()
		{
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.AutoSize = true;
			flowLayoutPanel.Dock = DockStyle.Top;
			flowLayoutPanel.Padding = new Padding(5, 2, 5, 2);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			for (int i = 0; i < views.Length; i++)
			{
				int index = i;
				Button button = new Button();
				button.Text = views[i];
				button.AutoSize = true;
				button.FlatStyle = FlatStyle.Flat;
				button.Padding = new Padding(6, 1, 6, 1);
				Button button2 = button;
				button2.FlatAppearance.BorderSize = 0;
				button2.Click += delegate
				{
					section = index;
					RenderEconomy();
				};
				flowLayoutPanel2.Controls.Add(button2);
				sections[i] = button2;
			}
			economyPage.Controls.Add(economyBody);
			economyPage.Controls.Add(flowLayoutPanel2);
			economyPage.Controls.Add(summary);
			pages.TabPages.Add(economyPage);
			pages.SelectedIndexChanged += delegate
			{
				RenderEconomy();
			};
		}

        bool economyDirty14;
		private void RenderEconomy()
		{
			if (game == null || pages.SelectedTab != economyPage)
			{
                economyDirty14=true;
				return;
			}
			economyDirty14=false;
            var restoreDraft=EconomyDraft14();
			if (shownCareer != game)
			{
				selectedArena = game.Club;
				statementYear = 0;
				shownCareer = game;
			}
            if(!Running14)game.Reconcile(game.Club);
			ClubAccount clubAccount = game.Accounts[game.Club];
			summary.Text = Nhl82.Is(game.Club)?Hockey.Clubs[game.Club]+"   •   "+game.BudgetHeadline82().Replace("\r\n","   •   ")+"   •   Билет "+(clubAccount.Ticket/10m).ToString("N1")+" $":"   " + Hockey.Clubs[game.Club] + "     •     Счёт  " + Rubles(game.Money(game.Club)) + "     •     Свободно на оклады  " + (game.Cap73(game.Club) - game.Payroll(game.Club)) + " млн ₽     •     Билет  " + clubAccount.Ticket + " ₽";
			for (int i = 0; i < sections.Length; i++)
			{
				sections[i].BackColor = ((i == section) ? Color.FromArgb(217, 235, 244) : Color.White);
				sections[i].ForeColor = Color.FromArgb(20, 66, 92);
			}
			economyBody.SuspendLayout();
			try
			{
				while (economyBody.Controls.Count > 0)
				{
					economyBody.Controls[0].Dispose();
				}
				if (section == 0)
				{
					RenderMap();
				}
				if (section == 1)
				{
					RenderSales(clubAccount);
				}
				if (section == 2)
				{
					RenderInvestments(clubAccount);
				}
				if (section == 3)
				{
					RenderStatement(clubAccount);
				}
				if (section == 4)
				{
					RenderTrips(clubAccount);
				}
				if (section == 5)
				{
					RenderPlan(clubAccount);
				}
				if (section == 6)
				{
					RenderForecast(clubAccount);
				}
				if (section == 7)
				{
					RenderSupport(clubAccount);
				}
				if (section == 8)
				{
					RenderBudget(clubAccount);
				}
				if (section == 9) RenderCommerce6();
                if(Nhl82.Is(game.Club))Currency82(economyBody);
                if(section==1)Track14(economyBody);
                restoreDraft();
			}
			finally
			{
				economyBody.ResumeLayout(true);
			}
		}

		private static Label Line(string text, int width = 750)
		{
			Label label = new Label();
			label.Text = text;
			label.AutoSize = true;
			label.MaximumSize = new Size(width, 0);
			label.Margin = new Padding(5, 6, 4, 5);
			label.ForeColor = Color.FromArgb(30, 60, 78);
			return label;
		}

		private static FlowLayoutPanel Column()
		{
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Fill;
			flowLayoutPanel.FlowDirection = FlowDirection.TopDown;
			flowLayoutPanel.AutoScroll = true;
			flowLayoutPanel.WrapContents = false;
			flowLayoutPanel.Padding = new Padding(10);
			return flowLayoutPanel;
		}

		private static FlowLayoutPanel Row()
		{
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.AutoSize = true;
			flowLayoutPanel.WrapContents = false;
			flowLayoutPanel.Margin = new Padding(2);
			return flowLayoutPanel;
		}

		private void RenderMap()
		{
			int[] ids7=game.Offices7.Where(t=>Nhl82.Is(t)==Nhl82.Is(game.Club)).ToArray();
			ClubMap map = new ClubMap(ids7);
			FlowLayoutPanel flowLayoutPanel = Column();
			flowLayoutPanel.Dock = DockStyle.Right;
			flowLayoutPanel.Width = Math.Max(265, Math.Min(375, economyBody.Width / 3));
			ComboBox list = new ComboBox
			{
				DropDownStyle = ComboBoxStyle.DropDownList,
				Width = flowLayoutPanel.Width - 45
			};
			list.Items.AddRange(ids7.Select((t,i) => (i+1) + " · " + Hockey.Clubs[t]+(game.Leagues==null?"":"  ·  "+game.LeagueName7(t))).ToArray());
			Label info = Line("", flowLayoutPanel.Width - 48);
			flowLayoutPanel.Controls.Add(list);
			flowLayoutPanel.Controls.Add(info);
			list.SelectedIndexChanged += delegate
			{
				int selectedIndex = list.SelectedIndex;
				if (selectedIndex >= 0)
				{
					map.Selected=selectedIndex;
					selectedArena=selectedIndex=ids7[selectedIndex];
					map.Invalidate();
					Arena arena = Arena.All[selectedIndex];
					ClubAccount clubAccount = game.Accounts[selectedIndex];
					ClubAccount clubAccount2 = game.Building(selectedIndex);
					ClubEntry[] array = clubAccount.Journal.Where((ClubEntry j) => j.Capacity > 0 && j.Day >= Career.August(game.SeasonYear)).ToArray();
					string text = ((array.Length == 0) ? "Пока нет домашних игр" : (array.Average((ClubEntry j) => (double)j.Crowd / (double)j.Capacity).ToString("P1") + " за " + array.Length + " игр"));
					ClubProfile clubProfile = Career.ProfileFor(selectedIndex);
					info.Text = arena.City + "  ·  UTC" + (arena.Zone<0?"":"+") + arena.Zone + "\r\n" + game.ArenaName63(selectedIndex) + "\r\n" + (TesterView21.Enabled?game.Origin63(selectedIndex)+"\r\n":"")+game.Terms63(selectedIndex) + (selectedIndex==game.Club ? " • " + Rubles(game.MatchRent(selectedIndex)) + " за матч\r\n" + (TesterView21.Enabled?clubProfile.Source+" • ":"")+"Поддержка " + Rubles(game.AnnualSupport(selectedIndex)+game.AdvanceDeduction7(selectedIndex)) + " в год\r\nЦель • топ-" + clubProfile.Target + "   Доверие " + clubAccount.Trust + "/100" : "") + "\r\n\r\nВместимость   " + game.Capacity(selectedIndex).ToString("N0") + "\r\nСостояние   " + clubAccount2.Condition.ToString("F0") + "/100\r\nЗаполняемость   " + text + "\r\nБилет   " + ClubMoney86.Cash(selectedIndex,clubAccount.Ticket) + "\r\nМеста на парковке   " + clubAccount.Parking + (selectedIndex==game.Club?"\r\nЦена участка   " + Rubles(game.ProjectPrice(selectedIndex,1)*1000000L):"")+"\r\n\r\nОт базы клуба   " + LeagueData.Distance(game.Club, selectedIndex).ToString("N0") + " км" + (game.Shared63(selectedIndex) ? "\r\nОбщая арена СКА и «Драконов»." : "") + "\r\n\r\nДеньги, права и состояние — игровые оценки.";
				}
			};
			map.SelectClub = delegate(int t)
			{
				list.SelectedIndex = t;
			};
			economyBody.Controls.Add(map);
			economyBody.Controls.Add(flowLayoutPanel);
			list.SelectedIndex = Array.IndexOf(ids7,selectedArena)>=0?Array.IndexOf(ids7,selectedArena):Array.IndexOf(ids7,game.Club);
		}

		private void RenderSales(ClubAccount b)
		{
			FlowLayoutPanel flowLayoutPanel = Column();
			FlowLayoutPanel flowLayoutPanel2 = Column();
			flowLayoutPanel2.Dock = DockStyle.Right;
			flowLayoutPanel2.Width = Math.Max(285, economyBody.Width * 4 / 10);
			int[] array = new int[5] { b.Ticket, b.Food, b.Drink, b.Shirt, b.ParkingFee };
			Heading(flowLayoutPanel, "Базовые цены на домашних матчах");
			Button button = new Button();
			button.AutoSize = true;
			button.Text = "Сравнить режимы  •  " + Career.PricePlans[b.PricePlan];
			Button button2 = button;
			button2.Click += delegate
			{
				section = 8;
				RenderEconomy();
			};
			flowLayoutPanel.Controls.Add(button2);
			string[] array2 = new string[5] { "Билет", "Еда", "Напиток", "Джерси", "Парковка" };
			string[] array3 = new string[5] { "место • стандарт", "порция", "стакан", "одна игровая форма", "одно авто за матч" };
			int[] array4 = { Rates232.TicketMin,Rates232.FoodMin,Rates232.DrinkMin,Rates232.ShirtMin,Rates232.ParkingMin };
			int[] array5 = { Rates232.TicketMax,Rates232.FoodMax,Rates232.DrinkMax,Rates232.ShirtMax,Rates232.ParkingMax };
			NumericUpDown[] fields = new NumericUpDown[5];
			for (int num = 0; num < array.Length; num++)
			{
				FlowLayoutPanel flowLayoutPanel3 = Row();
				Label label = Line(array2[num]);
				label.AutoSize = false;
				label.Size = new Size(104, Math.Max(24, Font.Height + 4));
				fields[num] = new NumericUpDown
				{
					Minimum = array4[num],
					Maximum = array5[num],
					Value = array[num],
					Increment = ((num == 3) ? 250 : 50),
					Width = 110
				};
				fields[num].AccessibleName = array2[num] + (Nhl82.Is(game.Club)?", ×0,1 USD за ":", рублей за ") + array3[num];
				flowLayoutPanel3.Controls.Add(label);
                fields[num].AccessibleName=array2[num];
				flowLayoutPanel3.Controls.Add(fields[num]);
				flowLayoutPanel3.Controls.Add(Line("₽  /  " + array3[num]));
				flowLayoutPanel.Controls.Add(flowLayoutPanel3);
			}
			CommerceLink6(flowLayoutPanel, "Коммерция • магазин и склад", 2);
			Button button3 = new Button();
			button3.AutoSize = true;
			button3.Text = "Применить цены и условия";
			Button button4 = button3;
			button4.Click += delegate
			{
				var rates=new Rates232((int)fields[0].Value,(int)fields[1].Value,(int)fields[2].Value,
					(int)fields[4].Value,b.PricePlan,b.Discount);
				Decide231(Order.Pricing231(game,rates,((int)fields[3].Value).ToString()));
			};
			flowLayoutPanel.Controls.Add(button4);
			Label fares = Line("", 390);
			Action sectorPrices = delegate
			{
				long num3 = (long)fields[0].Value;
				fares.Text = "Билет • эконом " + ClubMoney86.Cash(game.Club,num3*65/100) + "   /   стандарт " + ClubMoney86.Cash(game.Club,num3) + "   /   премиум " + ClubMoney86.Cash(game.Club,num3*210/100);
			};
			fields[0].ValueChanged += delegate
			{
				sectorPrices();
			};
			sectorPrices();
			flowLayoutPanel.Controls.Add(fares);
			flowLayoutPanel.Controls.Add(Line("Кнопка сохраняет базовые цены. Режим расчёта билетов выбирайте в «Бюджете». Скидка на абонемент сохраняется отдельно.", 395));
			flowLayoutPanel.Controls.Add(Line((b.Parking == 0) ? "Парковки у клуба пока нет. Сначала постройте её в разделе «Инфраструктура»." : ("Парковочных мест • " + b.Parking), 385));
			fields[4].Enabled = b.Parking > 0;
			flowLayoutPanel.Controls.Add(Line("Сектора • эконом 65%, стандарт 100%, премиум 210% базовой цены.", 350));
			if (b.PassYear == game.SeasonYear)
			{
				flowLayoutPanel.Controls.Add(Line("Зарезервировано по абонементам • " + b.PassCount + " мест.", 350));
			}
			else
			{
				flowLayoutPanel.Controls.Add(Line("Абонементы продаются 25 августа. Игр в пакете · "+game.HomeCount7(game.Club), 350));
				NumericUpDown discount = new NumericUpDown
				{
                    AccessibleName="Скидка на абонемент",
					Minimum = 0m,
					Maximum = Rates232.DiscountMax,
					Increment = 5m,
					Width = 68,
					Value = b.Discount
				};
				Label passes = Line("", 350);
				Action update = delegate
				{
					passes.Text = "Скидка на полный пакет • " + discount.Value + "%";
				};
				Button button5 = new Button();
				button5.Text = "Сохранить скидку";
				button5.AutoSize = true;
				Button button6 = button5;
				button6.Click += delegate
				{
                    Decide231(Order.ClubLocal231(game,"gate/rates",Order.RateFields231(Rates232.From(b,discount:(int)discount.Value))));
				};
				discount.ValueChanged += delegate
				{
					update();
				};
				update();
				FlowLayoutPanel flowLayoutPanel4 = Row();
				flowLayoutPanel4.Controls.Add(discount);
				flowLayoutPanel4.Controls.Add(Line("%"));
				flowLayoutPanel4.Controls.Add(button6);
				flowLayoutPanel.Controls.Add(flowLayoutPanel4);
				flowLayoutPanel.Controls.Add(passes);
			}
			var home=game.HomeDates6(game.Club).FirstOrDefault();
			Fixture next=home?.Item1;
			int num2=home?.Item2??1;
			int width = flowLayoutPanel2.Width - 42;
			Heading(flowLayoutPanel2, "Ближайшая домашняя игра");
			if (next != null)
			{
				flowLayoutPanel2.Controls.Add(Line(game.DateOf(next.Day) + " · " + Hockey.Clubs[next.Away] + (Career.Derby(game.Club, next.Away) ? " • дерби" : "") + ((num2 > 1) ? " • плей-офф" : ""), width));
				BoxOffice boxOffice = b.Orders.Find((BoxOffice x) => x.Day == next.Day);
				if (boxOffice != null)
				{
					flowLayoutPanel2.Controls.Add(Line("Уже куплено разовых билетов • " + boxOffice.Seats.Sum() + " на " + Rubles(boxOffice.Revenue), width));
				}
			}
			else
			{
				flowLayoutPanel2.Controls.Add(Line("Пока не назначена.", width));
			}
			flowLayoutPanel2.Controls.Add(Line("В регулярке продажи идут за 7, 3 и 1 день и в день игры. Новая цена действует только на оставшиеся места.", width));
			Heading(flowLayoutPanel2, "Финансовый советник");
			int[] suggested;
			flowLayoutPanel2.Controls.Add(Line(game.AdvisorNote(next, num2, out suggested), width));
			if (suggested != null)
			{
				Button button7 = new Button();
				button7.Text = "Подставить цены советника";
				button7.AutoSize = true;
				Button button8 = button7;
				button8.Click += delegate
				{
					for (int i = 0; i < fields.Length; i++)
					{
						if (fields[i].Enabled)
						{
							fields[i].Value = suggested[i];
						}
					}
				};
				flowLayoutPanel2.Controls.Add(button8);
				flowLayoutPanel2.Controls.Add(Line("Проверьте значения слева и нажмите «Применить цены и условия».", width));
			}
			Button button9 = new Button();
			button9.Text = "Рынок штаба • советники";
			button9.AutoSize = true;
			Button button10 = button9;
			button10.Click += delegate
			{
				OpenStaffMarket(5);
			};
			flowLayoutPanel2.Controls.Add(button10);
			Heading(flowLayoutPanel2, "Последние матчи • цена в день игры и выручка");
			foreach (ClubEntry item in b.Journal.Where((ClubEntry x) => x.Capacity > 0).Reverse().Take(6))
			{
				flowLayoutPanel2.Controls.Add(Line(game.DateOf(item.Day) + " · " + Hockey.Clubs[item.Opponent] + "   " + ((item.Price > 0) ? ClubMoney86.Cash(game.Club,item.Price) : "—") + "   " + item.Crowd + "/" + item.Capacity + "   " + Rubles(item.Tickets), width));
			}
			if (b.LastGate < 0)
			{
				flowLayoutPanel2.Controls.Add(Line("История появится после первого матча.", width));
			}
			if (game.Room == null) CommerceLink6(flowLayoutPanel2, "Прогноз матча и питания", 1);
			economyBody.Controls.Add(flowLayoutPanel);
			economyBody.Controls.Add(flowLayoutPanel2);
		}

		private void RenderSupport(ClubAccount b)
		{
			FlowLayoutPanel flowLayoutPanel = Column();
			economyBody.Controls.Add(flowLayoutPanel);
			Heading(flowLayoutPanel, "Болельщики • лояльность " + b.Loyalty.ToString("F1") + " / 100");
			flowLayoutPanel.Controls.Add(Line("На спрос влияют звёзды обеих команд, календарь и важность игры. Болельщики запоминают цены. Лояльность меняется после домашних игр и влияет на спонсорские предложения."));
			Button button = new Button();
			button.Text = ((b.Campaign > 0) ? ("Реклама • осталось игр " + b.Campaign) : "Реклама на три домашних матча • 3 млн ₽");
			button.AutoSize = true;
			button.Enabled = b.Campaign == 0;
			Button button2 = button;
			button2.Click += delegate
			{
				Decide231(Order.ClubLocal231(game,"partners/promo"));
			};
			flowLayoutPanel.Controls.Add(button2);
			Heading(flowLayoutPanel, "Медицинский штаб");
			flowLayoutPanel.Controls.Add(Line("Расширенный штаб сокращает сроки новых травм и набора формы. Условия фиксируются на 90 дней, оплата ежемесячно в содержании клуба." + ((game.Day < b.MedicalUntil) ? (" Смена с " + game.DateOf(b.MedicalUntil)) : "")));
			Choice(flowLayoutPanel,Career.MedicalPlans232.Select(x=>NhlMoney82.Caption(game.Club,x)).ToArray(),b.Medics,"Закрепить",game.Day>=b.MedicalUntil,
				j=>Decision231.ClubLocal(game,"health/med",j));
			Heading(flowLayoutPanel, "Медицинский отчёт");
			if (!game.Players.Concat(game.Reserve82).Any((Player x) => x.Team == game.Club && (x.ReturnDay > game.Day || x.RehabDays > 0)))
			{
				flowLayoutPanel.Controls.Add(Line("Травмированных и восстанавливающихся игроков нет."));
			}
			foreach (Player item in game.Players.Concat(game.Reserve82).Where((Player x) => x.Team == game.Club && (x.ReturnDay > game.Day || x.RehabDays > 0)))
			{
				flowLayoutPanel.Controls.Add(Line(item.Name + " • " + game.HealthText(item)));
			}
		}

		private readonly Browse63 infrastructure = new Browse63();
		private void RenderInvestments(ClubAccount b)
		{
			if(game.Room!=null) { economyBody.Controls.Add(Line("В совместной карьере откройте «Мой клуб» → «Инвестиции», «Арена» или «Здоровье».")); return; }
			economyBody.Controls.Add(new WorksDesk63(game,infrastructure,action=>Change(action)));
		}

		private static ListView FinanceList(string[] columns, int[] widths)
		{
			ListView listView = new ListView();
			listView.View = View.Details;
			listView.Dock = DockStyle.Fill;
			listView.FullRowSelect = true;
			listView.GridLines = false;
			listView.HideSelection = false;
			ListView listView2 = listView;
			for (int i = 0; i < columns.Length; i++)
			{
				listView2.Columns.Add(columns[i], widths[i]);
			}
			return listView2;
		}

		private void RenderStatement(ClubAccount b)
		{
			int year = ((statementYear == 0) ? game.SeasonYear : statementYear);
			ComboBox filter = new ComboBox
			{
				Dock = DockStyle.Top,
				DropDownStyle = ComboBoxStyle.DropDownList
			};
			for (int num = game.SeasonYear; num >= 2026; num--)
			{
				filter.Items.Add(Career.SeasonName(num));
			}
			filter.SelectedIndex = game.SeasonYear - year;
			filter.SelectedIndexChanged += delegate
			{
				statementYear = game.SeasonYear - filter.SelectedIndex;
				RenderEconomy();
			};
			ClubEntry[] source = b.Journal.Where((ClubEntry j) => j.Day >= Career.August(year) && j.Day < Career.August(year + 1)).ToArray();
			FlowLayoutPanel totals = Column();
			totals.Dock = DockStyle.Right;
			totals.Width = 300;
			Action<string, long> action = delegate(string label, long value)
			{
				totals.Controls.Add(Line(label + "   " + Rubles(value), 256));
			};
			action("Билеты", source.Sum((ClubEntry x) => x.Tickets));
			action("Еда и напитки", source.Sum((ClubEntry x) => x.Food + x.Drinks));
			action("Мерч", source.Sum((ClubEntry x) => x.Merch));
			action("Парковка", source.Sum((ClubEntry x) => x.Parking));
			action("Абонементы", source.Sum((ClubEntry x) => x.Passes));
			action("Учредители", source.Sum((ClubEntry x) => x.Founder));
			action("Регион", source.Sum((ClubEntry x) => x.Region));
			action("Спонсоры и реклама", source.Sum((ClubEntry x) => x.Partners));
			action("Лига", source.Sum((ClubEntry x) => x.League));
			action("Арендаторы и концерты", source.Sum((ClubEntry x) => x.Events));
			action("Аренда и доля оператора", -source.Sum((ClubEntry x) => x.Rent + (x.Capacity>0 ? x.Settlement : 0)));
            action("Пособия и взносы", -source.Where(x=>x.Capacity==0).Sum(x=>x.Settlement));
			action("Аппарат клуба", -source.Sum((ClubEntry x) => x.StaffCost));
			action("База и обеспечение", -source.Sum((ClubEntry x) => x.Operations));
			action("Страхование и сервис", -source.Sum((ClubEntry x) => x.Insurance));
			if (source.Any(x=>x.Bonus!=0)) action("Ранее выплачено", -source.Sum((ClubEntry x) => x.Bonus));
			action("Сборы", -source.Sum((ClubEntry x) => x.Camp));
			action("Проживание", -source.Sum((ClubEntry x) => x.Lodging));
			action("Проценты", -source.Sum((ClubEntry x) => x.Interest));
			action("Кредит и погашение", source.Sum((ClubEntry x) => x.DebtFlow));
            if(source.Any(x=>x.FundFlow16!=0))action("Займы КХЛ и возврат",source.Sum(x=>x.FundFlow16));
			action("Зарплаты", -source.Sum((ClubEntry x) => x.Salary));
			action("Арена и закупки", -source.Sum((ClubEntry x) => x.Costs));
			action("Поездки", -source.Sum((ClubEntry x) => x.Travel));
			action("Вложения", -source.Sum((ClubEntry x) => x.Investment));
			action("Сделки и штаб", source.Sum((ClubEntry x) => x.Other));
			action("Итог", source.Sum((ClubEntry x) => x.Net));
			totals.Controls.Add(Line("Учёт с " + game.DateOf(b.Opened) + ". Зарплаты и поддержка в конце месяца. Итог показывает движение денег с учётом займов.", 255));
			ListView listView = FinanceList(new string[4] { "Дата", "Операция", "Зрители", "Итог, "+ClubMoney86.Million(game.Club) }, new int[4] { 99, 271, 80, 145 });
			foreach (ClubEntry item in source.Reverse())
			{
				ListViewItem listViewItem = new ListViewItem(new string[4]
				{
					Career.Period21(item,game.DateOf(item.Day)),
					item.Description,
					(item.Crowd == 0) ? "" : item.Crowd.ToString("N0"),
					(item.Net/ClubMoney86.Scale(game.Club)/1000000m).ToString("+0.000;-0.000;0")
				});
				listViewItem.ForeColor = ((item.Net < 0) ? Color.Maroon : Color.DarkGreen);
				listViewItem.ToolTipText = item.Capacity==0 ? item.Description+" · "+Rubles(item.Net) : "Аренда и комиссия " + Rubles(item.Rent + item.Settlement) + " · билеты " + Rubles(item.Tickets) + " · еда " + Rubles(item.Food) + " · напитки " + Rubles(item.Drinks) + " · партнёры " + Rubles(item.Partners) + " · мерч " + Rubles(item.Merch) + " · парковка " + Rubles(item.Parking);
				listView.Items.Add(listViewItem);
			}
			listView.ShowItemToolTips = true;
			economyBody.Controls.Add(listView);
			economyBody.Controls.Add(totals);
			economyBody.Controls.Add(filter);
		}

		private void RenderTrips(ClubAccount b)
		{
			Player[] source = game.Players.Where((Player p) => p.Team == game.Club).ToArray();
			Fixture fixture = game.NextClubGame();
			int home = fixture?.Home??game.Club;
			int key = (from p in source
				group p by p.Origin into g
				orderby g.Count() descending
				select g).First().Key;
			Label label = new Label();
			label.Dock = DockStyle.Top;
			label.Height = 82;
			label.Padding = new Padding(9);
			label.Text = fixture==null?"Следующий матч пока не назначен. Ниже указаны фактические расходы на выезды.":"Сейчас   " + Arena.All[key].City + "    ·    Следующий матч   " + game.DateOf(fixture.Day) + " в городе " + Arena.All[home].City + "    ·    " + LeagueData.Distance(key, home).ToString("N0") + " км по прямой\r\nСдвиг внутренних часов в среднем   " + source.Average((Player p) => Math.Abs(p.ClockGap)).ToString("F1") + " ч. Адаптация — один час за сутки. Индивидуальные значения есть в тренировках.";
			Label value = label;
			ListView listView = FinanceList(new string[3] { "Дата выезда", "Маршрут", "Затраты" }, new int[3] { 135, 465, 170 });
			foreach (var item in b.Trips21().Reverse())
			{
				listView.Items.Add(new ListViewItem(new string[3]
				{
					game.DateOf(item.Day),
					item.Route,
					Rubles(item.Travel + item.Lodging)
				}));
			}
			economyBody.Controls.Add(listView);
			economyBody.Controls.Add(value);
		}

		private void OfferOutside(StaffCandidate p)
		{
			Form f = new Form
			{
				Text = "Переговоры · " + p.Name,
				Font = Font,
				ClientSize = new Size(540, 180),
				StartPosition = FormStartPosition.CenterParent
			};
			Label info = new Label
			{
				Dock = DockStyle.Top,
				Height = 100,
				Text = NhlMoney82.Caption(game.Club,game.ExternalTerms(p)) + ((game.MovePremium(p) > 0) ? " Надбавка моделирует переезд и неопределённость международного контракта." : ""),
				Padding = new Padding(8)
			};
			NumericUpDown pay = new NumericUpDown
			{
				Minimum = 1m,
				Maximum = Career.StaffMax232,
				Value = game.RequestedStaffSalary(p),
				Dock = DockStyle.Top
			};
			Button button = new Button();
			button.Dock = DockStyle.Bottom;
			button.Height = 38;
			button.Text = NhlMoney82.Caption(game.Club,"Предложить годовой оклад, млн ₽");
			button.Enabled = game.CanApproach(p);
			Button button2 = button;
            button2.Click+=(s,e)=>ConfirmHire232(f,p,null,(int)pay.Value,game.Fee23(p,null),result=>{
                info.Text=result;
                if(game.HeadName(game.Club)==p.Name)f.Close();
            });
			f.Controls.Add(pay);
			f.Controls.Add(info);
			f.Controls.Add(button2);
			ShowDesk(f);
		}

		private void OpenFarm(int initial = 0,string focusId=null)
		{
            if(Nhl82.Is(game.Club)){OpenCap82();return;}
			if (FocusDesk("ВХЛ и резерв"))
			{
				if (focusId!=null)
				{
					var existing=Desks.First(d=>d.Text=="ВХЛ и резерв");
					(existing.Tag as Action<string>)?.Invoke(focusId);
				}
				else if (initial == 2)
				{
					Desks.First((Form d) => d.Text == "ВХЛ и резерв").Controls.OfType<FlowLayoutPanel>().SelectMany((FlowLayoutPanel p) => p.Controls.OfType<Button>()).First((Button b) => b.Text == "Отказы")
						.PerformClick();
				}
				return;
			}
			Form f = new Form
			{
				Text = "ВХЛ и резерв",
				ClientSize = new Size(1040, 650),
				MinimumSize = new Size(755, 480),
				Font = Font,
				BackColor = Color.White
			};
			Label banner = new Label
			{
				Dock = DockStyle.Top,
				BackColor = ink,
				ForeColor = Color.White,
				Padding = new Padding(12, 9, 5, 4),
				Height = 68
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.AutoSize = true;
			flowLayoutPanel.Dock = DockStyle.Top;
			flowLayoutPanel.BackColor = Color.FromArgb(230, 239, 247);
			flowLayoutPanel.Padding = new Padding(6, 3, 6, 3);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			string[] source = new string[10] { "Основной состав", "Резерв", "Отказы", "Таблица ВХЛ", "Статистика ВХЛ", "Штаб", "Драки", "Составы ВХЛ", "Календарь ВХЛ", "Переходы" };
			FlowLayoutPanel flowLayoutPanel3 = new FlowLayoutPanel();
			flowLayoutPanel3.Dock = DockStyle.Top;
			flowLayoutPanel3.AutoSize = true;
			flowLayoutPanel3.Padding = new Padding(6, 4, 0, 4);
			FlowLayoutPanel flowLayoutPanel4 = flowLayoutPanel3;
			Affiliate[] partners = game.Farms7().Where((Affiliate a) => a.Parent == game.Club).ToArray();
			ComboBox target = Choice((partners.Length == 0) ? new string[1] { "Нет партнёра ВХЛ" } : partners.Select((Affiliate a) => a.Name + ((game.World73?game.LinkFor73(Registry7.VSlot(a.Id))?.Dependent==true:a.Limit==40)?" · фарм":" · партнёр")).ToArray());
			target.Width = 215;
			ComboBox pos = Choice(new string[4] { "Все амплуа", "Вратарь", "Защитник", "Нападающий" });
			pos.Width = 155;
			ComboBox years = Choice(Enumerable.Range(2026, game.SeasonYear - 2025).Reverse().Select(Career.SeasonName)
				.ToArray());
			years.Width = 108;
			ComboBox team = Choice(new string[1] { "Все клубы ВХЛ" }.Concat(game.Farms7().Select(x=>x.Name)).Concat(Affiliate.All.Select(x=>x.Name)).Distinct().ToArray());
			team.Width = 185;
			ComboBox stage = Choice(new string[2] { "Регулярный сезон", "Плей-офф" });
			stage.Width = 175;
			CheckBox only = new CheckBox
			{
				Text = "Мой клуб",
				Checked = true,
				AutoSize = true,
				Margin = new Padding(7, 7, 5, 3)
			};
			CheckBox delegateDepth = new CheckBox
			{
				Text = "Помощь с составом летом",
				Checked = game.DelegateDepth,
				AutoSize = true,
				Margin = new Padding(8, 7, 5, 3)
			};
			delegateDepth.CheckedChanged += delegate
			{
				if (delegateDepth.Checked != game.DelegateDepth)
				{
                    bool requested=delegateDepth.Checked;
                    delegateDepth.Checked=game.DelegateDepth;
                    void ApplyHelp()
                    {
                        Decide231(NewOrder231("help",confirm:requested));
                        if(!f.IsDisposed)delegateDepth.Checked=game.DelegateDepth;
                    }
                    if(requested)Desk14.Ask(f,"Помощь штаба","Каждое лето штаб сможет продлевать на год договоры при дефиците позиции, вызывать резерв и искать свободных агентов при нехватке вратарей, игроков на позиции или риске недобора до пола. Спонсоры и магазин настраиваются отдельно. Продажи и отказы останутся за вами.",ApplyHelp,()=>!game.DelegateDepth);
                    else ApplyHelp();
				}
			};
			flowLayoutPanel4.Controls.AddRange(new Control[7] { years, target, team, stage, pos, only, delegateDepth });
			SortableTable grid = new SortableTable
			{
				Dock = DockStyle.Fill,
				BorderStyle = BorderStyle.None,
				ForeColor = ink
			};
			SetupTable(grid);
			ImageList rowSize = new ImageList
			{
				ImageSize = new Size(1, 26)
			};
			grid.SmallImageList = rowSize;
			f.FormClosed += delegate
			{
				rowSize.Dispose();
			};
			FlowLayoutPanel flowLayoutPanel5 = new FlowLayoutPanel();
			flowLayoutPanel5.Dock = DockStyle.Bottom;
			flowLayoutPanel5.AutoSize = true;
			flowLayoutPanel5.Padding = new Padding(7, 4, 6, 6);
			FlowLayoutPanel flowLayoutPanel6 = flowLayoutPanel5;
			TextBox info = new TextBox
			{
				ReadOnly = true,
				Multiline = true,
				ScrollBars = ScrollBars.Vertical,
				BackColor = Color.FromArgb(238, 245, 251),
				ForeColor = ink,
				Height = 104,
				BorderStyle = BorderStyle.FixedSingle,
				Dock = DockStyle.Bottom
			};
			Func<string, Button> func = (string text) => new Button
			{
				Text = text,
				FlatStyle = FlatStyle.Flat,
				AutoSize = true,
				BackColor = blue,
				ForeColor = Color.White,
				Padding = new Padding(6, 3, 6, 3)
			};
			Button act = func("Отправить в ВХЛ");
			Button brief = func("После травмы · 21 день");
			Button profile = func("Карточка игрока");
			Button history = func("Статистика по сезонам");
			Button school = func("Выпускники");
			Button academy=func("МХЛ и академия"); academy.Click+=(s,e)=>OpenAcademy41();
			Button market = func("Рынок штаба");
			flowLayoutPanel6.Controls.AddRange(new Control[7] { academy, act, brief, profile, history, school, market });
			int view = initial;
			bool busy = false;
			int maxYear = game.SeasonYear;
			Button[] nav = source.Select(func).ToArray();
			Func<Player> pick = () => (grid.SelectedItems.Count != 1) ? null : (grid.SelectedItems[0].Tag as Player);
			Func<int> destination = () => (partners.Length != 0) ? partners[Math.Max(0, target.SelectedIndex)].Id : (-1);
			Func<int> yr = () => maxYear - Math.Max(0, years.SelectedIndex);
			Func<Player, bool> matches = (Player p) => pos.SelectedIndex == 0 || pos.Text == p.Position;
			Action describe = delegate
			{
				if (!busy)
				{
					Player player = pick();
					act.Visible = view <= 2;
					brief.Visible = view == 0;
					profile.Visible = view <= 2 || view == 4 || view == 7;
					school.Visible = view < 2;
					market.Visible = view == 5;
					history.Visible = view == 1 || view == 4 || view == 7;
					Button button = history;
					bool enabled = (profile.Enabled = player != null);
					button.Enabled = enabled;
					if (view == 5)
					{
						profile.Visible = true;
						profile.Enabled = grid.SelectedItems.Count > 0;
						profile.Text = "Досье специалиста";
					}
					else
					{
						profile.Text = "Карточка игрока";
					}
					bool flag2 = player != null && player.ReturnDay <= game.Day;
					act.Enabled = flag2;
					brief.Enabled = flag2 && game.RehabLoan(player) && partners.Length > 0 && game.OpenWaiverDate && game.Date.AddDays(21.0) <= new DateTime(game.SeasonYear + 1, 1, 23);
					if (view == 0)
					{
						act.Text = ((player != null && !player.CanGoDirect) ? "На отказы · 48 ч" : "Отправить в ВХЛ");
						act.Enabled = flag2 && partners.Length > 0 && game.FarmSlot(game.Club, destination()) && (player.CanGoDirect || game.OpenWaiverDate);
						info.Text = ((partners.Length == 0) ? "Для этого клуба нет подтверждённого партнёра ВХЛ. Доступен внутренний резерв." : ((player == null) ? "Выберите хоккеиста и команду назначения." : (player.Name + " · " + player.Kind + " · " + game.VisibleWage41(player) + " млн ₽ в год. При переводе зарплата остаётся в бюджете. \r\n" + (player.CanGoDirect ? "Перевод без списка отказов. Вызовите обратно из раздела «Резерв»." : "Другие клубы смогут получить игрока без компенсации. После травмы можно выбрать до 21 дня без отказов. Верните его до истечения срока, иначе он попадёт на отказы автоматически.") + "\r\nСрок отказов в игре — до 23 января. Травмированных переводить нельзя.")));
					}
					else if (view == 1)
					{
						act.Text = "Вызвать в КХЛ";
						act.Enabled = flag2 && player.WaiverUntil == 0 && player.LastFarmGame != game.Day;
						info.Text = ((player == null) ? "Резерв по выбранному амплуа пуст." : (player.Name + " · " + player.AgeText344(game.Date)+" · "+player.MeasurementsText() + (TesterView21.Enabled?" · "+player.Source:"") + "\r\n" + (player.JuniorRights ? "Первый вызов оформляет договор на два сезона, 3 млн ₽ в год." : "Действующий договор · без повторной оплаты.") + "  Штаб по развитию · " + game.CoachDevelopment(player.Team, player).ToString("F0") + "/100." + " "+game.IntelNote9(game.Club,player) + "\r\n" + ((player.WaiverUntil > 0) ? ("Решение по отказам " + game.DateOf(player.WaiverUntil)) : ((player.LastFarmGame == game.Day) ? "Сегодня уже сыграл в ВХЛ. Вызов со следующего дня." : ((player.ShortUntil > 0) ? ("Вернуть до " + game.DateOf(player.ShortUntil)) : "Если в КХЛ нет здоровых вратарей, штаб вызовет доступного перед матчем.")))));
					}
					else if (view == 2)
					{
						act.Text = ((player != null && player.Claims.Contains(game.Club)) ? "Отозвать заявку" : "Подать заявку");
						act.Enabled = player != null && (player.Claims.Contains(game.Club) || (game.Lower7(game.Club)?game.ClaimIssue87(player,game.Club)==null:game.MayClaim(player, game.Club)));
						info.Text = ((player == null) ? "Список отказов пуст. Заявки принимаются 48 часов, в этот период игрок не выходит на лёд." : (player.Name + " · " + Hockey.Clubs[player.Team] + " · " + game.VisibleWage41(player) + " млн ₽ в год. Условия сохраняются, компенсации нет. Решение " + game.DateOf(player.WaiverUntil) + (game.Lower7(game.Club)?". ВХЛ · до 15 января приоритет у новых клубов, затем у худших по прошлому сезону. С 15 января по текущей таблице. ":". Приоритет у клуба ниже в таблице. До 15 ноября учитывается прошлая регулярка, затем текущая. ") + ((player.Team == game.Club) ? "Ваш игрок." : (act.Enabled ? "" : "Проверьте потолок, пол зарплат и легионеров."))));
					}
					else if (view == 3)
					{
						VhlLine line = ((grid.SelectedItems.Count == 0) ? null : (grid.SelectedItems[0].Tag as VhlLine));
						info.Text = game.Vhl7(yr()).Length+" клубов · "+2*(game.Vhl7(yr()).Length-1)+" матчей · первые 16 выходят в плей-офф. Серии до четырёх побед. Двойной щелчок открывает статистику клуба. Для просмотра всех игроков выберите «Составы ВХЛ».";
						if (line != null)
						{
							TextBox textBox = info;
							textBox.Text = textBox.Text + "\r\n" + string.Join("    ", from g in game.VhlGames.Where((VhlGame g) => g.Year == yr() && (g.Home == line.Id || g.Away == line.Id)).Reverse().Take(5)
								select game.DateOf(g.Day) + "  " + Affiliate.NameOf(g.Home) + " " + g.A + ":" + g.B + " " + Affiliate.NameOf(g.Away));
						}
						IGrouping<int, VhlGame> grouping = (from g in game.VhlGames
							where g.Year == yr() && g.Stage == 4
							group g by g.Winner).FirstOrDefault((IGrouping<int, VhlGame> g) => g.Count() == 4);
						if (grouping != null)
						{
							TextBox textBox2 = info;
							textBox2.Text = textBox2.Text + "\r\nКубок Петрова · " + Affiliate.NameOf(grouping.Key);
						}
					}
					else if (view == 4)
					{
						info.Text = "Статистика по сезонам и клубам. ОБ% — доля отражённых бросков. Вклад учитывается в той команде, за которую игрок провёл матч.";
                    }
                    else if (view == 7)
                    {
                        info.Text = player == null ? "Выберите клуб и амплуа." :
                            player.Name + " · " + Affiliate.NameOf(game.PlayingV7(player)) + " · " + player.MeasurementsText()
                            + "\r\n" + (player.Team < 0 ? "Самостоятельный клуб ВХЛ. Прямой вызов в КХЛ недоступен." :
                                game.World73?game.Card73(player):"Клуб КХЛ · " + Hockey.Clubs[player.Team] + (player.Team == game.Club ? ". Для вызова откройте «Резерв»." : "."))
                            + (TesterView21.Enabled?"\r\n"+player.Source:"");
                    }
                    else if (view == 9)
                    {
                        info.Text = "Летние переходы после выпуска МХЛ. Ориентир клуба ВХЛ в модели — 4 вратаря, 11 защитников и 18 нападающих. В приоритете уровень, потенциал и игровая практика." +
                            "\r\nВне лиг — хоккеист продолжает карьеру за пределами моделируемых турниров. Его статистика прошедших сезонов сохраняется.";
                    }
                    else if (view == 8)
                    {
                        info.Text = yr() == game.LegacyVhlYear41 ? "Начатый в 0.40 сезон завершается по прежнему расписанию. Показаны сыгранные матчи." :
                            (yr() == 2026 ? "Регулярный сезон 2026/27 · календарь ВХЛ от 2 сентября до 18 марта." :
                                           game.FieldFor7(yr())?.Custom==true?"Регулярный сезон · календарь по участникам сезона.":"Регулярный сезон · модель на основе календаря 2026/27.") +
                            " Результаты моделируются. Матчи плей-офф появляются после проведения. ОТ — дополнительное время.";
                    }
                    else if (view == 5)
					{
						info.Text = "Оценка меняется по итогам сезона. Учитываются место относительно плана, плей-офф, стаж и число матчей. Отдельно показаны бывшие игроки, которые проходят стажировку или уже доступны на рынке.";
					}
					else
					{
						info.Text = yr() < game.SeasonYear
							? "За завершённый сезон сохранены счёт, число драк и реакция скамейки. Дважды щёлкните по строке, чтобы открыть итоги матча."
							: "Драки в официальных матчах КХЛ. Пять минут каждому при равных составах. Зачинщик может получить дополнительный штраф. Реакция партнёров зависит от ситуации. Подробности — в протоколе матча.";
					}
				}
			};
			Action render = delegate
			{
				if (!busy)
				{
					Player keep = pick();
					busy = true;
					try
					{
						if (maxYear != game.SeasonYear)
						{
							maxYear = game.SeasonYear;
							years.Items.Insert(0, Career.SeasonName(maxYear));
							years.SelectedIndex = 0;
						}
						Button[] array2 = nav;
						foreach (Button button in array2)
						{
							button.BackColor = ((button == nav[view]) ? blue : Color.White);
							button.ForeColor = ((button == nav[view]) ? Color.White : ink);
						}
						delegateDepth.Visible = view < 2;
						target.Visible = view == 0;
						years.Visible = view == 3 || view == 4 || view == 6 || view == 8 || view == 9;
						team.Visible = view == 4 || view == 7 || view == 8;
						stage.Visible = view == 4;
						pos.Visible = view < 3 || view == 4 || view == 7 || view == 9;
						only.Visible = view == 5 || view == 6 || view == 9;
						string text = ((partners.Length == 0) ? "Внутренний резерв" : string.Join("   ·   ", partners.Select((Affiliate a) => a.Name + "  " + game.Farm.Count((Player x) => x.AffiliateId == a.Id && !x.JuniorRights) + "/" + a.Limit)));
						banner.Text = Hockey.Clubs[game.Club] + "   /   " + game.DateOf(game.Day) + "     ·     Свободно на оклады " + (game.Cap73(game.Club) - game.Payroll(game.Club)) + " млн ₽\r\n" + text + "     ·     Список отказов   " + game.WaiverPool87(game.Club).Count();
						grid.BeginUpdate();
						grid.ClearSort();
						grid.Items.Clear();
						grid.Columns.Clear();
						Action<string, int[]> action = delegate(string labels, int[] widths)
						{
							string[] array4 = labels.Split('|');
							for (int j = 0; j < array4.Length; j++)
							{
								grid.Columns.Add(array4[j], widths[j]);
							}
							TrackTable41(grid, "vhl-" + view);
						};
						Action<object, object[]> action2 = delegate(object item, object[] cells)
						{
							ListViewItem listViewItem = new ListViewItem(cells.Select((object x) => Convert.ToString(x)).ToArray())
							{
								Tag = item
							};
							if (grid.Items.Count % 2 == 1)
							{
								listViewItem.BackColor = Color.FromArgb(241, 246, 251);
							}
							grid.Items.Add(listViewItem);
							if (item != null && item == keep)
							{
								listViewItem.Selected = true;
							}
						};
						if (view <= 2)
						{
							action("Хоккеист|Амплуа|Возраст|Ур. КХЛ|Команда|Договор|млн ₽|Готовность", new int[8] { 183, 125, 75, 79, 148, 150, 65, 161 });
							IEnumerable<Player> source2 = ((view == 0) ? game.Players.Where((Player p) => p.Team == game.Club) : ((view == 1) ? game.Farm.Where((Player p) => p.Team == game.Club) : game.WaiverPool87(game.Club)));
							foreach (Player item in from p in source2.Where(matches)
								orderby game.Mid36(p) descending, p.Name
								select p)
							{
								string text2 = ((item.WaiverUntil > 0) ? ((item.Claims.Contains(game.Club) ? "Заявка · " : "До ") + game.DateOf(item.WaiverUntil)) : ((item.ReturnDay > game.Day) ? ("Травма до " + game.Return63(item)) : ((item.ShortUntil > 0) ? ("До " + game.DateOf(item.ShortUntil)) : ((item.LastFarmGame == game.Day) ? "Сыграл в ВХЛ" : "Готов"))));
								action2(item, new object[8]
								{
									item.Name,
									item.Position,
									item.DisplayAge344(game.Date),
									game.Rating36(item),
									(view == 1) ? Affiliate.NameOf(item.AffiliateId) : Hockey.Clubs[item.Team],
									item.Relief ? "Подмена" : (item.JuniorRights ? "Резерв" : item.Kind),
									game.VisibleWage41(item),
									text2
								});
							}
						}
						else if (view == 3)
						{
							action("№|Клуб ВХЛ|Связь с КХЛ|Тип|И|В|Шайбы|Очки", new int[8] { 48, 202, 205, 133, 64, 65, 100, 81 });
							int num3 = 0;
							VhlLine[] array3 = game.VhlTable(yr());
							foreach (VhlLine row in array3)
							{
								Affiliate[] all = game.Farms7(yr());
								Func<Affiliate, bool> predicate = (Affiliate x) => x.Id == row.Id;
								Affiliate affiliate = all.Single(predicate);
								action2(row, new object[8]
								{
									++num3,
									affiliate.Name,
									(affiliate.Parent < 0) ? "—" : Hockey.Clubs[affiliate.Parent],
									affiliate.Parent<0?"—":(game.World73?game.FieldFor7(yr())?.Links.Any(l=>l.Affiliate==affiliate.Id && l.Dependent)==true:affiliate.Limit==40)?"Фарм":"Партнёр",
									row.Games,
									row.Wins,
									row.For + " : " + row.Against,
									row.Points
								});
								if (affiliate.Parent == game.Club || Registry7.VSlot(affiliate.Id)==game.Club)
								{
									grid.Items[num3 - 1].BackColor = Color.FromArgb(205, 240, 226);
								}
							}
						}
						else if (view == 4)
						{
							action("Игрок|Команда|Амплуа|И|Мин|Г|П|О|ОБ%|Проп.|Ур. КХЛ", new int[11]
							{
								191, 165, 128, 50, 68, 45, 45, 45, 75, 65,
								84
							});
							foreach (VhlStat item2 in from s in game.VhlStats
								where s.Year == yr() && s.Stage == stage.SelectedIndex && (team.SelectedIndex == 0 || team.Text == Affiliate.NameOf(s.Team)) && (pos.SelectedIndex == 0 || pos.Text == s.Position)
								orderby s.Goals + s.Assists descending, s.Minutes descending
								select s)
							{
								Player player = game.FindPro(item2.Id);
								action2(player, new object[11]
								{
									item2.Name,
									Affiliate.NameOf(item2.Team),
									item2.Position,
									item2.Games,
									item2.Minutes,
									item2.Goals,
									item2.Assists,
									item2.Goals + item2.Assists,
									item2.SaveRate,
									(item2.Position == "Вратарь") ? item2.Against.ToString() : "—",
									(player == null) ? "—" : game.Rating36(player)
								});
							}
						}
						else if (view == 5)
						{
							action("Специалист|Роль|Клуб|Ур.|Последний пересмотр", new int[5] { 185, 173, 136, 54, 455 });
							foreach (StaffCandidate c in from s in game.PeopleMarket.Concat(game.Graduates.Where(g=>g.ReadyYear>game.SeasonYear))
								where s.Role < 5 && !s.Name.Contains(" · ")
								select s)
							{
								List<StaffContract> staffDeals = game.StaffDeals;
								Func<StaffContract, bool> predicate2 = (StaffContract x) => x.Name == c.Name;
								StaffContract staffContract = staffDeals.FirstOrDefault(predicate2);
								StaffRecord staffRecord = game.StaffRecords.FirstOrDefault((StaffRecord x) => x.Name == c.Name);
								if (!only.Checked || (staffContract != null && staffContract.Club == game.Club) || (staffRecord != null && staffRecord.Team == game.Club))
								{
									action2(c, new object[5]
									{
										c.Name,
										StaffCandidate.Roles[c.Role],
										(staffContract != null) ? Hockey.Clubs[staffContract.Club] : ((c.ReadyYear > game.SeasonYear) ? "Стажировка" : (game.MarketOrigin(c) ?? "Свободен")),
										game.Grade(c),
										(c.ReadyYear > game.SeasonYear) ? ("Доступен летом " + c.ReadyYear) : ((staffRecord == null || staffRecord.LastYear == 0) ? "Оценка после сезона" : (staffRecord.LastReview + " · " + ProgressRow.Signed(staffRecord.LastChange)))
									});
								}
							}
						}
						else if (view == 7)
                        {
                            action("Хоккеист|Клуб ВХЛ|Амплуа|Возраст|Рост, см|Вес, кг|Уровень|Контракт", new int[]{195,166,135,86,80,82,86,178});
                            foreach (var skater in game.Farms7().SelectMany(a=>game.LowerRoster7(a.Id)).Where(p => p.WaiverUntil == 0 &&
                                    (team.SelectedIndex == 0 || team.Text == Affiliate.NameOf(game.PlayingV7(p))) && matches(p))
                                    .OrderBy(p => game.PlayingV7(p)).ThenBy(p => p.Position).ThenByDescending(p => game.Mid36(p)).ThenBy(p=>p.Name))
                            {
                                action2(skater, new object[]{ skater.Name, Affiliate.NameOf(game.PlayingV7(skater)), skater.Position,
                                    skater.DisplayAge344(game.Date), skater.HeightCm, skater.WeightKg.ToString("F1"),
                                    game.Rating36(skater), skater.Team < 0 ? "Самостоятельный" : Hockey.Clubs[skater.Team] });
                            }
                        }
                        else if (view == 9)
                        {
                            action("Хоккеист|Амплуа|Возраст|Оценка сейчас|Из резерва|Куда|Причина",new int[]{179,123,78,126,158,174,197});
                            foreach (var move41 in game.VhlMoves41.Where(x => x.Year == yr() &&
                                    (!only.Checked || x.Parent == game.Club) &&
                                    (pos.SelectedIndex == 0 || Career.FarmRoles[x.Position] == pos.Text)))
                            {
                                action2(move41, new object[]{move41.Name, Career.FarmRoles[move41.Position],
                                    move41.Year - move41.Birth,game.FindPro(move41.Id) is Player moved?game.Rating36(moved):"—",
                                    move41.From > 0 ? Affiliate.NameOf(move41.From) : (move41.Parent >= 0 ? Hockey.Clubs[move41.Parent] : "Резерв"),
                                    move41.To > 0 ? Affiliate.NameOf(move41.To) : "Вне лиг",
                                    move41.Graduate ? "Конкурс после МХЛ" : "Мало игр · " + move41.Games });
                            }
                        }
                        else if (view == 8)
                        {
                            action("Дата|Стадия|Хозяева|Счёт|Гости",new int[]{127,191,216,139,220});
                            foreach (var fixture41 in game.VhlSchedule41(yr()).Where(g => team.SelectedIndex == 0 ||
                                     team.Text == Affiliate.NameOf(g.Home) || team.Text == Affiliate.NameOf(g.Away)).OrderBy(g => g.Day))
                            {
                                string score41 = fixture41.A + fixture41.B == 0 ? "—" : fixture41.A + " : " + fixture41.B + (fixture41.Extra ? " ОТ" : "");
                                action2(fixture41, new object[]{game.DateOf(fixture41.Day),
                                    new string[]{"Регулярный сезон","1/8 финала","1/4 финала","Полуфинал","Финал"}[fixture41.Stage],
                                    Affiliate.NameOf(fixture41.Home),score41,Affiliate.NameOf(fixture41.Away)});
                            }
                        }
                        else
                        {
                            bool past = yr() < game.SeasonYear;
                            action(past ? "Дата|Матч|Драки|Счёт|Реакция скамейки" : "Дата|Матч|Драки|Участники|Реакция скамейки",
                                past ? new int[] { 117, 355, 82, 115, 190 } : new int[] { 108, 244, 72, 355, 190 });
							foreach (PeriodGame m in (from g in game.SeasonMatches(yr())
								where g.Stage > 0 && g.Fights > 0 && (!only.Checked || g.Home == game.Club || g.Visitors == game.Club)
								select g).Reverse())
							{
								string detail = past || m.SummaryOnly ? m.Score[0] + ":" + m.Score[1]
									: string.Join(", ", from v in m.BoxVisits
										where v.Coincidental
										select m.Squad.Single(p => p.Id == v.Player).Name);
								action2(m, new object[5]
								{
									game.DateOf(m.Day),
									Hockey.Clubs[m.Home] + " — " + Hockey.Clubs[m.Visitors],
									m.Fights,
									detail,
									ProgressRow.Signed(m.FightSpirit[0]) + " / " + ProgressRow.Signed(m.FightSpirit[1])
								});
							}
						}
						if (grid.Items.Count > 0 && grid.SelectedItems.Count == 0)
						{
							grid.Items[0].Selected = true;
						}
					}
					finally
					{
						grid.EndUpdate();
						busy = false;
					}
					describe();
				}
			};
			for (int num = 0; num < nav.Length; num++)
			{
				int index = num;
				flowLayoutPanel2.Controls.Add(nav[num]);
				nav[num].Click += delegate
				{
					view = index;
					render();
				};
			}
			ComboBox[] array = new ComboBox[5] { years, pos, target, team, stage };
			foreach (ComboBox comboBox in array)
			{
				comboBox.SelectedIndexChanged += delegate
				{
					render();
				};
			}
			only.CheckedChanged += delegate
			{
				render();
			};
			grid.SelectedIndexChanged += delegate
			{
				describe();
			};
			history.Click += delegate
			{
				OpenPlayerHistory(pick());
			};
			profile.Click += delegate
			{
				if (view == 5 && grid.SelectedItems.Count == 1)
				{
					OpenEntity(f, grid.SelectedItems[0].Tag);
				}
				else
				{
					Player player = pick();
					if (player != null)
					{
						OpenProfile(player, f);
					}
				}
			};
			grid.DoubleClick += delegate
			{
				if (view == 3 && grid.SelectedItems.Count == 1)
				{
					VhlLine vhlLine = (VhlLine)grid.SelectedItems[0].Tag;
					view = 4;
					team.SelectedItem = Affiliate.NameOf(vhlLine.Id);
					render();
				}
				else if (view == 6 && grid.SelectedItems.Count == 1)
				{
					var result = grid.SelectedItems[0].Tag as PeriodGame;
					ShowMatchResult(result);
				}
				else if (view == 5)
				{
					profile.PerformClick();
				}
			};
			school.Click += delegate
			{
				OpenDraft();
			};
			market.Click += delegate
			{
				OpenStaffMarket();
			};
			Action<bool> run = delegate(bool shortLoan)
			{
				Player p = pick();
                if(p!=null && view==2)
                {
                    var option=game.WaiverChoices87(p,game.Club).FirstOrDefault();
                    if(option!=null)WaiverDesk87.Confirm(f,option,()=>{var text=Decide231(NewOrder231("claim",p,confirm:option.Submit));render();info.Text=text;});
                    return;
                }
                if(p==null)return;
					int page = view;
                    var order=page==0 ? NewOrder231(shortLoan?"rehab":"down",p,destination()) :
                        page==1 ? NewOrder231("promote",p) : NewOrder231("claim",p,confirm:!p.Claims.Contains(game.Club));
                void ApplyMove()
                {
                    string text=Decide231(order);
					render();
					info.Text = text + "\r\n" + info.Text;
                }
                if(page!=0 || p.CanGoDirect)ApplyMove();
                else Desk14.Ask(f,"Список отказов",p.Name + " · " + (shortLoan ? "Если через 21 день вы не вернёте игрока, он автоматически попадёт на отказы." : game.WaiverText87(p)) + " Продолжить?",ApplyMove,
                    ()=>p.Team==game.Club && !p.CanGoDirect && view==page && pick()==p && destination()==order.Option);
			};
			act.Click += delegate
			{
				run(false);
			};
			brief.Click += delegate
			{
				run(true);
			};
			f.Controls.Add(grid);
			f.Controls.Add(info);
			f.Controls.Add(flowLayoutPanel6);
			f.Controls.Add(flowLayoutPanel4);
			f.Controls.Add(flowLayoutPanel2);
			f.Controls.Add(banner);
			Action<string> reveal=id=>{view=1;pos.SelectedIndex=0;render();FocusRow42(grid,id);};
			f.Tag=reveal;
			f.Shown += delegate
			{
				if (focusId==null) render(); else reveal(focusId);
			};
			ShowDesk(f, render);
		}

		private string PositionLabel(Player p)
		{
			if (!game.CountsAt64(p.Team,p))
			{
				return p.Position;
			}
			return "Л · " + p.Position;
		}

		private string ForeignNote(Player p)
        {
            string text=TesterView21.Country(game.CountryCard64(p));
            if(p.Team!=game.Club && game.CountsAt64(game.Club,p))
            {
                if(game.Domestic82(game.Club,p) && !game.CanRegister(game.Club,p))
                    text+="\r\n"+(game.Registration73(game.Club,p)??ForeignQuota.KeeperWarning);
            }
            return text;
        }

        private string QuotaText(MatchSelection selected)
		{
			int num = game.ClubForeign().Count();
			string text = "В клубе " + num + "   ·   В заявке " + selected.All.Count(p=>game.CountsAt64(game.Club,p));
			if (!game.QuotaApplies64(game.Club))
			{
				return Nhl82.Is(game.Club) ? "НХЛ · лимита на легионеров нет" : "Российский лимит не действует";
			}
			if(game.World73 && game.Lower7(game.Club))return "В клубе "+num+" из 5 с командированными   ·   На матч "+selected.All.Count(p=>game.CountsAt64(game.Club,p))+"   ·   Вратари "+game.ClubForeign().Count(p=>p.Position=="Вратарь")+" из "+game.KeeperLimit64(game.Club);
			return text + " из " + 5 + "   ·   Вратари " + selected.Keepers.Count(p=>game.CountsAt64(game.Club,p)) + " из 1";
		}

		private Button quotaButton;
        private void OpenForeignDesk()
		{
			if (FocusDesk("Страны и квоты"))
			{
				return;
			}
			Form form = new Form
			{
				Text = "Страны и квоты",
				ClientSize = new Size(822, 422),
				MinimumSize = new Size(640, 350),
				Font = Font,
				BackColor = BackColor
			};
			Label header = new Label
			{
				Dock = DockStyle.Top,
				Height = 54,
				BackColor = ink,
				ForeColor = Color.White,
				Padding = new Padding(14, 0, 0, 0),
				TextAlign = ContentAlignment.MiddleLeft
			};
			SortableTable list = new SortableTable
			{
				Dock = DockStyle.Fill
			};
			SetupTable(list);
			list.Columns.Add("Хоккеист", 210);
			list.Columns.Add("Страна", 120);
			list.Columns.Add("Амплуа", 125);
			list.Columns.Add("Уровень", 85);
			list.Columns.Add("Заявка на сегодня", 245);
			Label note = new Label
			{
				Dock = DockStyle.Bottom,
				Height = 74,
				Padding = new Padding(12, 7, 10, 0)
			};
			Button open = new Button
			{
				Dock = DockStyle.Bottom,
				Height = 38,
				Text = "Открыть карточку игрока",
				BackColor = blue,
				ForeColor = Color.White,
				FlatStyle = FlatStyle.Flat
			};
			open.Click += delegate
			{
				OpenProfile(SelectedFrom(list), form);
			};
			list.SelectedIndexChanged += delegate
			{
				open.Enabled = SelectedFrom(list) != null;
			};
			Action action = delegate
			{
				MatchSelection selected = game.ClubSelection();
				bool flag = game.QuotaApplies64(game.Club);
				Player[] array = (from p in (flag ? game.ClubForeign() : game.Players.Where(x=>x.Team==game.Club && !x.Retired))
					orderby selected.All.Contains(p) descending, p.Name
					select p).ToArray();
				Player player = SelectedFrom(list);
				header.Text = Hockey.Clubs[game.Club] + "   /   " + game.DateOf(game.Day) + "      " + QuotaText(selected);
				list.BeginUpdate();
				list.Items.Clear();
				Player[] array2 = array;
				foreach (Player player2 in array2)
				{
					bool flag2 = selected.All.Contains(player2);
					bool flag3 = player2.Position == "Вратарь";
					bool flag4 = flag && (selected.All.Count(p=>game.CountsAt64(game.Club,p)) >= 5 || (flag3 && selected.Keepers.Any(p=>game.CountsAt64(game.Club,p))));
					string text = (flag2 ? (flag3 ? ((player2 == selected.Keepers[0]) ? "В заявке · старт" : "В заявке · запасной") : "В заявке") : ((player2.ReturnDay > game.Day) ? ("Травма до " + game.Return63(player2)) : (flag4 ? "Резерв · лимит заполнен" : "Резерв · выбор тренера")));
					ListViewItem listViewItem = new ListViewItem(new string[5]
					{
						player2.Name,
						ForeignQuota.DisplayCountry(player2),
						player2.Position,
						game.Rating36(player2),
						text
					})
					{
						Tag = player2,
						ForeColor = (flag2 ? Color.Teal : ((player2.ReturnDay > game.Day) ? Color.Firebrick : Color.SlateGray))
					};
					list.Items.Add(listViewItem);
					listViewItem.Selected = player2 == player;
				}
				list.EndUpdate();
				if (list.SelectedItems.Count == 0 && list.Items.Count > 0)
				{
					list.Items[0].Selected = true;
				}
				open.Enabled = SelectedFrom(list) != null;
				note.Text = ((flag && array.Length == 0) ? "В клубе нет легионеров. " : "") + (game.World73 && game.Lower7(game.Club)?"ВХЛ · до пяти легионеров в клубе. "+(game.KeeperLimit64(game.Club)==0?"Вратарь-легионер не допускается.":"До одного вратаря-легионера.")+" Лимиты заявки — 32 своих, всего 42, до 17 игроков 25+ и до семи игроков 29+.":flag ? "На матч можно заявить до пяти легионеров. Среди них может быть не более одного вратаря, включая запасного. Полевых игроков в клубе может быть больше. Состав пересчитывается перед матчем." : "Здесь показаны страны игроков состава. Российская квота для вашего клуба не действует.");
			};
			form.Controls.AddRange(new Control[4] { list, header, note, open });
			ShowDesk(form, action);
			action();
		}

		private void OpenHistory()
		{
            if(!TesterView21.Enabled)return;
			LeagueArchive data = new LeagueArchive();
			Form form = new Form();
			form.Name="Tester21";
            form.Text = "Архив и проверка прогнозов КХЛ";
			form.ClientSize = new Size(930, 640);
			form.Font = Font;
			form.StartPosition = FormStartPosition.CenterParent;
			Form form2 = form;
			ComboBox filter = Choice(new string[2] { "С предматчевой линией", "Все матчи" }.Concat(game.OfficeNames7()).ToArray());
			filter.Dock = DockStyle.Top;
			SortableTable table = new SortableTable
			{
				Dock = DockStyle.Fill
			};
			SetupTable(table);
			string[] array = new string[6] { "Дата", "Хозяева", "Гости", "За 60 мин", "Итог", "Линии" };
			foreach (string text in array)
			{
				table.Columns.Add(text, (text == "Хозяева" || text == "Гости") ? 180 : 107);
			}
			TextBox detail = new TextBox
			{
				Multiline = true,
				ReadOnly = true,
				ScrollBars = ScrollBars.Vertical,
				Dock = DockStyle.Bottom,
				Height = 245
			};
			Label summary = new Label
			{
				Dock = DockStyle.Bottom,
				Height = 29
			};
			Action select = delegate
			{
				detail.Text = ((table.SelectedItems.Count == 0) ? "" : data.Detail((string[])table.SelectedItems[0].Tag));
			};
			Action render = delegate
			{
				table.BeginUpdate();
				table.Items.Clear();
				string[][] scores = data.Scores;
				foreach (string[] array2 in scores)
				{
					string[][] array3 = data.Prices(array2);
					if ((filter.SelectedIndex != 0 || array3.Length != 0) && (filter.SelectedIndex <= 1 || !(filter.Text != array2[2]) || !(filter.Text != array2[3])))
					{
						table.Items.Add(new ListViewItem(new string[6]
						{
							array2[1],
							array2[2],
							array2[3],
							array2[7] + ":" + array2[8],
							array2[4] + ":" + array2[5] + " " + array2[6],
							string.Join(", ", array3.Select((string[] b) => b[3]))
						})
						{
							Tag = array2
						});
					}
				}
				table.EndUpdate();
				if (table.Items.Count > 0)
				{
					table.Items[0].Selected = true;
				}
				summary.Text = "Матчей в выборке: " + table.Items.Count + ". Выберите строку для разбора.";
				select();
			};
			table.SelectedIndexChanged += delegate
			{
				select();
			};
			filter.SelectedIndexChanged += delegate
			{
				render();
			};
			form2.Controls.Add(table);
			form2.Controls.Add(summary);
			form2.Controls.Add(detail);
			form2.Controls.Add(filter);
			form2.Shown += delegate
			{
				render();
			};
			ShowDesk(form2);
		}

		private void SetSkillChoices()
		{
			string text = marketSkill.Text;
			var fields=Skills31.For(false).Select(d=>d.Name);
			var keepers=Skills31.For(true).Select(d=>d.Name);
			var first=marketPosition.Text=="Вратарь"?keepers:marketPosition.SelectedIndex==0?fields.Union(keepers):fields;
			marketSkill.Items.Clear();
			marketSkill.Items.Add("Любая характеристика");
			marketSkill.Items.AddRange(first.Concat(new string[2] { "Рост, см", "Вес, кг" }).ToArray());
			marketSkill.DropDownWidth=Math.Max(marketSkill.Width,marketSkill.Items.Cast<string>()
				.Max(name=>TextRenderer.MeasureText(name,marketSkill.Font).Width)+42);
			marketSkill.SelectedIndex = Math.Max(0, marketSkill.Items.IndexOf(text));
		}

		private void ResetMarket()
		{
			settingFilters = true;
			try
			{
				pool73.SelectedIndex=filterClub73.SelectedIndex=0;
                marketQuery.Clear();
				ComboBox comboBox = marketPosition;
				int selectedIndex = (marketStyle.SelectedIndex = 0);
				comboBox.SelectedIndex = selectedIndex;
				SetSkillChoices();
				marketSkill.SelectedIndex = 0;
				SetMarketRange();
				minSkill.Value = 1m;
				maxSkill.Value = 100m;
				minFit.Value = 65m;
			}
			finally
			{
				settingFilters = false;
			}
			ApplyMarket();
		}

		private void SetMarketRange()
		{
			int num = ((marketSkill.Text == "Рост, см") ? 230 : ((marketSkill.Text == "Вес, кг") ? 160 : 100));
			if (maxSkill.Maximum == (decimal)num)
			{
				return;
			}
			bool flag = settingFilters;
			settingFilters = true;
			try
			{
				minSkill.Value = 1m;
				NumericUpDown numericUpDown = minSkill;
				decimal maximum = (maxSkill.Maximum = num);
				numericUpDown.Maximum = maximum;
				maxSkill.Value = num;
				if (num != 100)
				{
					minSkill.Value = ((num == 230) ? 150 : 50);
				}
			}
			finally
			{
				settingFilters = flag;
			}
		}

		private void ApplyMarket()
		{
			minFit.Enabled = marketStyle.SelectedIndex > 0;
			NumericUpDown numericUpDown = minSkill;
			bool enabled = (maxSkill.Enabled = marketSkill.SelectedIndex > 0);
			numericUpDown.Enabled = enabled;
			if (!settingFilters && !refreshing && game != null)
			{
				Player selected = Selected;
				((SortableTable)players).ClearSort();
				refreshing = true;
				try
				{
					FillMarket((selected == null) ? null : selected.Id);
				}
				finally
				{
					refreshing = false;
				}
				if (Selected != selected)
				{
					Defaults();
				}
				Details();
				if (Selected == null)
				{
					reply.Clear();
				}
			}
		}

		private void BuildMarket(TabPage market, TabControl tabs)
		{
			string[] array = new string[6] { "Хоккеист", "Клуб", "Амплуа", "Оценка", "Стиль", "Навык" };
			int[] array2 = new int[6] { 157, 110, 137, 78, 82, 81 };
			for (int i = 0; i < array.Length; i++)
			{
				players.Columns.Add(array[i], array2[i]);
			}
			AddPlayerColumns41(players, 3);
			players.Columns.Add(SortableTable.Pay14,220);
			LabelAt(market, "Имя или фамилия", 12, 5, 183, 22);
			Place(market, marketQuery, 12, 28, 186, 29);
			LabelAt(market, "Амплуа", 207, 5, 129, 22);
			Place(market, marketPosition, 207, 28, 131, 29);
			LabelAt(market, "Стиль", 347, 5, 163, 22);
			Place(market, marketStyle, 347, 28, 159, 29);
			TermHelp21.Mark(LabelAt(market, "Порог", 513, 5, 63, 22),"Минимальная совместимость игрока с выбранным стилем команды.");
			Place(market, minFit, 513, 28, 61, 29);
			LabelAt(market, "Характеристика", 584, 5, 171, 22);
			Place(market, marketSkill, 584, 28, 169, 29);
			LabelAt(market, "От", 760, 5, 53, 22);
			Place(market, minSkill, 760, 28, 54, 29);
			LabelAt(market, "До", 820, 5, 53, 22);
			Place(market, maxSkill, 820, 28, 54, 29);
			ActionAt(market, "Сбросить", 882, 25, 95, delegate
			{
				ResetMarket();
			});
			SetSkillChoices();
			minFit.Value = 65m;
			maxSkill.Value = 100m;
			ApplyMarket();
            SearchDelay21(marketQuery,ApplyMarket,()=>settingFilters || refreshing);
			marketPosition.SelectedIndexChanged += delegate
			{
				if (!settingFilters)
				{
					settingFilters = true;
					try
					{
						SetSkillChoices();
						SetMarketRange();
					}
					finally
					{
						settingFilters = false;
					}
					ApplyMarket();
				}
			};
			marketSkill.SelectedIndexChanged += delegate
			{
				if (!settingFilters)
				{
					SetMarketRange();
				}
				ApplyMarket();
			};
			marketStyle.SelectedIndexChanged += delegate
			{
				ApplyMarket();
			};
			minFit.ValueChanged += delegate
			{
				ApplyMarket();
			};
			minSkill.ValueChanged += delegate
			{
				if (minSkill.Value > maxSkill.Value)
				{
					maxSkill.Value = minSkill.Value;
				}
				ApplyMarket();
			};
			maxSkill.ValueChanged += delegate
			{
				if (maxSkill.Value < minSkill.Value)
				{
					minSkill.Value = maxSkill.Value;
				}
				ApplyMarket();
			};
            pool73.DropDownWidth=230;filterClub73.DropDownWidth=215;
            Place(market,pool73,12,68,117,28);
            Place(market,filterClub73,135,68,131,28);
            ActionAt(market,"Рынок лиг  ↗",272,65,107,(o,x)=>MarketDesk73());
            worldMarket85=ActionAt(market,"Международный рынок",385,65,188,(o,x)=>OpenInternational85());
            pool73.SelectedIndexChanged+=(o,x)=>ApplyMarket();
            filterClub73.SelectedIndexChanged+=(o,x)=>ApplyMarket();
            Place(market, players, 12, 105, 562, 323);
			Place(market, filterSummary, 12, 432, 562, 41);
			interest = ActionAt(market, "В список интересов", 12, 479, 170, delegate
			{
				Mark(Selected);
			});
			ActionAt(market, "Выбрать скаута", 186, 479, 134, delegate
			{
				OpenScoutPickerV2(Selected);
			});
			Button more = ActionAt(market, "Действия ▾", 324, 479, 100, delegate
			{
			});
			ActionAt(market, "Совет финансиста", 428, 479, 146, delegate
			{
				FinancialOpinion();
			});
			more.Click+=(s,e)=>{ if (Selected!=null) ShowActions42(more,new Point(0,more.Height),Selected.Id,true); else Desk14.Note(this,"Выберите хоккеиста в таблице рынка."); };
			Panel scroll = new Panel
			{
				AutoScroll = true
			};
			Place(market, scroll, 586, 70, 393, 173);
			card.AutoSize = true;
			card.MaximumSize = new Size(360, 0);
			card.ForeColor = ink;
			scroll.Controls.Add(card);
			scroll.SizeChanged += delegate
			{
				card.MaximumSize = new Size(Math.Max(100, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 3), 0);
			};
			wageLabel82=LabelAt(market, "Оклад, млн ₽", 586, 251, 109, 23);
			LabelAt(market, "Лет", 699, 251, 45, 23);
			LabelAt(market, "Роль", 751, 251, 129, 23);
			feeLabel82=LabelAt(market, "Клубу, млн ₽", 885, 251, 99, 23);
			TermHelp21.Mark(wageLabel82,"Оклад игрока за сезон. Проверьте валюту и единицу суммы над полем.");
            TermHelp21.Mark(feeLabel82,"Разовая сумма за переход. Её получит клуб, которому принадлежит игрок.");
            Place(market, wage, 586, 277, 100, 29);
			Place(market, years, 699, 277, 45, 29);
			Place(market, role, 751, 277, 126, 29);
			Place(market, fee, 885, 277, 90, 29);
			role.DropDownWidth=195;
			Panel termScroll = new Panel
			{
				AutoScroll = true
			};
			Place(market, termScroll, 586, 309, 393, 86);
			terms.AutoSize = true;
			terms.MaximumSize = new Size(360, 0);
			termScroll.Controls.Add(terms);
			termScroll.SizeChanged += delegate
			{
				terms.MaximumSize = new Size(Math.Max(100, termScroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 3), 0);
			};
			send.Text = "Сделать предложение";
			ClubUi.ActiveColor(send,blue);
			send.ForeColor = Color.White;
			send.FlatStyle = FlatStyle.Flat;
			Place(market, send, 586, 398, 389, 34);
			send.Click += delegate
			{
				Player p = Selected;
				if (p != null)
				{
                    if(game.HasNhl82 && !game.Domestic82(game.Club,p)){OpenNegotiation36(p);return;}
                    if(Nhl82.Is(p.Team)){OpenTrade82(p.Id);return;}
                    if(ExchangeOnly87(p)){OpenSwap(p);return;}
                    if(game.Desk73(p.Team,game.Club) || game.Rights73(p)){OfferDesk73(p);return;}
                    var order=Contract231(p,"offer",(int)wage.Value,(int)years.Value,role.SelectedIndex,(int)fee.Value);
                    Confirm231(p,DeskCommands231.OfferText(order),order.Confirmed());
				}
			};
			reply.Multiline = true;
			reply.ReadOnly = true;
			reply.ScrollBars = ScrollBars.Vertical;
			Place(market, reply, 586, 441, 389, 72);
		}

		private void BuildMatchDesk()
		{
			matchTitle21=LabelAt(matchTab, "Контрольный матч", 16, 14, 299, 38);
            Title(matchTitle21, 16);
			LabelAt(matchTab, "Хозяева", 18, 66, 90, 27);
			Place(matchTab, homeClub, 115, 62, 180, 30);
			LabelAt(matchTab, "Гости", 308, 66, 56, 27);
			Place(matchTab, awayClub, 365, 62, 145, 30);
			Place(matchTab, homeAdvantage, 323, 16, 175, 30);
            var explainer=LabelAt(matchTab,"Как читать прогноз",526,19,250,27);
            diagnostic21.Add(explainer);
            TermHelp21.Mark(explainer,
                "Средний прогноз голов в основное время. Победа в овертайме или по буллитам сюда не входит.");
			awayClub.SelectedIndex = 1;
			diagnostic21.Add(ActionAt(matchTab, "Сравнить с КХЛ", 526, 58, 190, delegate
			{
				CompareScores();
			}));
			diagnostic21.Add(ActionAt(matchTab, "Архив сезона", 733, 58, 220, delegate
			{
				OpenHistory();
			}));
			for (int num = 0; num < 2; num++)
			{
				int num2 = 18 + 480 * num;
				Place(matchTab, profiles[num], num2, 118, 450, 83);
				LabelAt(matchTab, "Система", num2, 208, 110, 24);
				LabelAt(matchTab, "Вратарь", num2 + 206, 208, 155, 24);
				Place(matchTab, trialStyle[num], num2, 236, 195, 31);
				Place(matchTab, trialGoalie[num], num2 + 206, 236, 238, 31);
				trialStyle[num].SelectedIndexChanged += delegate
				{
					RenderPreview();
				};
				trialGoalie[num].SelectedIndexChanged += delegate
				{
					RenderPreview();
				};
			}
			Place(matchTab, projection, 18, 298, 937, 83);
			Title(projection, 14);
			Place(matchTab, matchContext, 18, 384, 935, 48);
			ActionAt(matchTab, "Календарь и таблица", 18, 435, 270, delegate
			{
				if(game.HasNhl82)Overview24();else if(game.Lower7(game.Club))OpenLicensing7(2);else OpenLeague();
			});
			ActionAt(matchTab, "История и статистика", 310, 435, 282, delegate { HistoryWindow5(); });
			diagnostic21.Add(ActionAt(matchTab, "Новый тестовый матч", 613, 435, 350, delegate
			{
				OpenMatch(true);
			}));
			ActionAt(matchTab, "Вернуть выбор тренеров", 18, 480, 268, delegate
			{
				ResetPreview();
			});
			diagnostic21.Add(ActionAt(matchTab, "Калькулятор разницы сил", 310, 480, 282, delegate
			{
				OpenOdds();
			}));
			ActionAt(matchTab, "Контрольный матч по периодам", 613, 480, 350, delegate
			{
				OpenMatch();
			});
			homeClub.SelectedIndexChanged += delegate
			{
				if (homeClub.SelectedIndex == awayClub.SelectedIndex)
				{
					awayClub.SelectedIndex = Hockey.DefaultOpponent(homeClub.SelectedIndex);
				}
				ResetPreview();
			};
			awayClub.SelectedIndexChanged += delegate
			{
				if (awayClub.SelectedIndex == homeClub.SelectedIndex)
				{
					homeClub.SelectedIndex = Hockey.DefaultOpponent(awayClub.SelectedIndex);
				}
				ResetPreview();
			};
			homeAdvantage.CheckedChanged += delegate
			{
				RenderPreview();
			};
		}

		private void ResetPreview()
		{
			if (game == null)
			{
				return;
			}
			changingPreview = true;
			for (int i = 0; i < 2; i++)
			{
				int clubId = ((i == 0) ? homeClub.SelectedIndex : awayClub.SelectedIndex);
				trialStyle[i].SelectedIndex = game.SystemFor(clubId);
				trialGoalie[i].Items.Clear();
				trialGoalie[i].Items.Add("Выбор тренера");
				foreach (Player item in game.Players.Where((Player p) => p.Team == clubId && p.ReturnDay <= game.Day && p.Position == "Вратарь"))
				{
					trialGoalie[i].Items.Add(item.Name);
				}
				trialGoalie[i].SelectedIndex = 0;
			}
			changingPreview = false;
			RenderPreview();
		}

		private void RenderPreview()
		{
			if (changingPreview || game == null)
			{
				return;
			}
			if(homeClub.SelectedIndex<0 || awayClub.SelectedIndex<0)return;
            if(!TesterView21.Enabled)
            {
                profiles[0].Text=homeClub.Text+"   ·   хозяева";
                profiles[1].Text=awayClub.Text+"   ·   гости";
                projection.Text="Выберите команды, тактику и вратарей. Можно оставить выбор тренерскому штабу.\r\nРезультат контрольного матча сохранится в карьере.";
                matchContext.Text="Кнопка «Контрольный матч по периодам» открывает игру на текущую дату.";
                return;
            }
			SideProfile[] array = new SideProfile[2];
			for (int i = 0; i < 2; i++)
			{
				int team = ((i == 0) ? homeClub.SelectedIndex : awayClub.SelectedIndex);
				Player goalie = game.Players.FirstOrDefault((Player p) => p.Team == team && p.Name == trialGoalie[i].Text);
				array[i] = Projection.Preview9(game,team,trialStyle[i].SelectedIndex,goalie,game.Club);
				SideProfile sideProfile = array[i];
				profiles[i].Text = string.Format("{0}  ·  {1}\r\nОценка атаки ≈ {2:F0}    обороны ≈ {3:F0}\r\n{5}  ·  вратарь {4}", Hockey.Clubs[team], (i == 0) ? "хозяева" : "гости", sideProfile.Attack, sideProfile.Defence, goalie==null?"выбор штаба":game.Rating36(goalie), sideProfile.Starter);
			}
			MatchOdds matchOdds = Career.Forecast(array[0], array[1], homeAdvantage.Checked);
			projection.Text = string.Format("Ожидаемые шайбы   {0:F2}  :  {1:F2}      ·      всего {2:F2}\r\nХозяева   {3:P1}       Ничья   {4:P1}       Гости   {5:P1}", matchOdds.HomeGoals, matchOdds.AwayGoals, matchOdds.HomeGoals + matchOdds.AwayGoals, matchOdds.HomeWin, matchOdds.Draw, matchOdds.AwayWin);
			matchContext.Text = "Штаб оценивает четыре тройки, три пары и одного вратаря по сведениям клуба. Учитываются стиль, спецбригады и домашний лёд. Тестовые матчи можно повторять в тот же день.";
		}

		private static double ExactScore(double rate, int goals)
		{
			double num = Math.Exp(0.0 - rate);
			for (int i = 1; i <= goals; i++)
			{
				num *= rate / (double)i;
			}
			return num;
		}

		private void CompareScores()
		{
            if(!TesterView21.Enabled)return;
			SideProfile[] array = new SideProfile[2];
			for (int i = 0; i < 2; i++)
			{
				int team = ((i == 0) ? homeClub.SelectedIndex : awayClub.SelectedIndex);
				Player goalie = game.Players.FirstOrDefault((Player p) => p.Team == team && p.Name == trialGoalie[i].Text);
				array[i] = Projection.Preview9(game,team,trialStyle[i].SelectedIndex,goalie,game.Club);
			}
			MatchOdds matchOdds = Career.Forecast(array[0], array[1], homeAdvantage.Checked);
			string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LeagueScores_2026-12-06.csv");
			if (!File.Exists(path))
			{
				Desk14.Note(this, "Распакуйте таблицу счетов рядом с приложением.");
				return;
			}
			int[][] array2 = (from l in File.ReadAllLines(path).Skip(1)
				select l.Split(';') into r
				select new int[2]
				{
					int.Parse(r[7]),
					int.Parse(r[8])
				}).ToArray();
			string text = string.Format("{0} — {1}   ·   прогноз на 60 минут {2:F2} : {3:F2}\r\nКХЛ с 5 сентября по 6 декабря 2026 года   ·   {4} матчей   ·   средний тотал {5:F2}", Hockey.Clubs[homeClub.SelectedIndex], Hockey.Clubs[awayClub.SelectedIndex], matchOdds.HomeGoals, matchOdds.AwayGoals, array2.Length, array2.Average((int[] x) => x[0] + x[1]));
			int[] array3 = new int[2] { 7, 8 };
			foreach (int goals in array3)
			{
				double num2 = ExactScore(matchOdds.HomeGoals, goals) * ExactScore(matchOdds.AwayGoals, 1);
				double num3 = ExactScore(matchOdds.HomeGoals, 1) * ExactScore(matchOdds.AwayGoals, goals);
				Func<int[], bool> predicate = (int[] x) => x.Min() == 1 && x.Max() == goals;
				int num4 = array2.Count(predicate);
				text += string.Format("\r\n\r\n{0}:1 · победа хозяев {1:P2}, любой победитель {2:P2}.\r\nВ КХЛ с любым победителем {3} из {4} ({5:P2}).", goals, num2, num2 + num3, num4, array2.Length, (double)num4 / (double)array2.Length);
			}
			Desk14.Note(this, text + "\r\n\r\nРедкие точные счета здесь оценены по независимому Пуассону с указанными средними. Основной прогноз дополнительно учитывает снижение темпа при равном счёте в последние 10 минут.", "Счета и результативность КХЛ");
		}

		private void OpenClubPlans()
		{
			Form form = new Form();
			form.Text = "Составы и планы клубов";
			form.ClientSize = new Size(920, 505);
			form.StartPosition = FormStartPosition.CenterParent;
			form.Font = new Font("Segoe UI", 10f);
			Form form2 = form;
			SortableTable sortableTable = new SortableTable();
			sortableTable.Dock = DockStyle.Fill;
			SortableTable sortableTable2 = sortableTable;
			SetupTable(sortableTable2);
			sortableTable2.Columns.Add("Клуб", 150);
			sortableTable2.Columns.Add("Позиция", 150);
			sortableTable2.Columns.Add("В клубе", 85);
			sortableTable2.Columns.Add("Мест в заявке", 130);
			sortableTable2.Columns.Add("Резерв", 85);
			sortableTable2.Columns.Add("Скауты", 92);
			sortableTable2.Columns.Add("Финансы", 98);
			foreach (int team in game.Offices7)
			{
				string[] array = new string[3] { "Нападающий", "Защитник", "Вратарь" };
				foreach (string position in array)
				{
					int num = ((position == "Нападающий") ? 12 : ((position == "Защитник") ? 6 : 2));
					int num2 = game.Players.Count((Player p) => p.Team == team && p.Position == position);
					sortableTable2.Items.Add(new ListViewItem(new string[7]
					{
						Hockey.Clubs[team],
						position,
						num2.ToString(),
						num.ToString(),
						((num2 >= num) ? "+" : "") + (num2 - num),
						game.MarketScoutGrade(team, position),
						game.MarketDirectorGrade(team)
					}));
				}
			}
			TextBox textBox = new TextBox();
			textBox.Dock = DockStyle.Top;
			textBox.Height = 75;
			textBox.Multiline = true;
			textBox.ReadOnly = true;
			textBox.ScrollBars = ScrollBars.Vertical;
			textBox.Text = string.Join("\r\n", game.Offices7.Select(t => Hockey.Clubs[t] + "  ·  " + Hockey.Styles[game.SystemFor(t)] +
				(t==game.Club ? "  ·  свободно на оклады "+ClubMoney86.Amount(t,(game.Cap73(t)-game.Payroll(t))*1000000L) : "")));
			TextBox value = textBox;
			Label label = new Label();
			label.Dock = DockStyle.Bottom;
			label.Height = 88;
			label.Padding = new Padding(8);
			label.Text = "Скауты оценивают кандидатов по позициям. Чем выше оценка отдела, тем точнее прогноз. Финансист определяет размер заявки и резерв под потолком зарплат. Оценки служб — игровые, до 100 баллов.";
			Label value2 = label;
			form2.Controls.Add(sortableTable2);
			form2.Controls.Add(value);
			form2.Controls.Add(value2);
			ShowDesk(form2);
		}

		private Font LinkFont(Font font)
		{
			Font value;
			if (!linkFonts.TryGetValue(font.SizeInPoints, out value))
			{
				value = (linkFonts[font.SizeInPoints] = new Font(font, FontStyle.Underline));
			}
			return value;
		}

		private void FinancialOpinion()
		{
			Player p = Selected;
			if (p == null)
			{
				reply.Text = "Сначала выберите хоккеиста.";
				return;
			}
			if (game.ActiveFinancier() == null)
			{
				reply.Text = "Финансовый советник пока не нанят. Выберите его на рынке штаба.";
				OpenStaffMarket(5);
				return;
			}
			Form dlg = new Form
			{
				Text = "Совет финансиста · " + p.Name,
				Font = Font,
				ClientSize = new Size(500, 290),
				StartPosition = FormStartPosition.CenterParent
			};
			TextBox note = new TextBox
			{
				Multiline = true,
				ReadOnly = true,
				TabStop = false,
				BackColor = Color.White,
				Dock = DockStyle.Fill,
				ScrollBars = ScrollBars.Vertical
			};
			LinkLabel linkLabel = new LinkLabel();
			linkLabel.Text = p.Name;
			linkLabel.Dock = DockStyle.Top;
			linkLabel.Height = 34;
			linkLabel.TextAlign = ContentAlignment.MiddleLeft;
			LinkLabel linkLabel2 = linkLabel;
			linkLabel2.LinkClicked += delegate
			{
				OpenProfile(p, dlg);
			};
			dlg.Controls.Add(note);
			dlg.Controls.Add(linkLabel2);
			int length = (int)years.Value;
			int task = role.SelectedIndex;
			const int bonus = 0;
			Action action = delegate
			{
				note.Text = game.BudgetOpinion(p, length, task, bonus);
				note.Select(0, 0);
			};
			action();
			ShowDesk(dlg, action);
		}

		private void OpenCounter(ClubMessage msg)
		{
			if (msg == null || !string.IsNullOrEmpty(msg.Resolution))
			{
				return;
			}
			int seller = Array.IndexOf(Hockey.Clubs, msg.Sender);
			if (seller < 0)
			{
				return;
			}
			Player[] ours = (from x in game.Players
				where x.Team == game.Club && !x.Retired
				orderby x.Name
				select x).ToArray();
			Player[] theirs = (from x in game.Players
				where x.Team == seller && !x.Retired
				orderby x.Name
				select x).ToArray();
			int num = Array.FindIndex(ours, (Player x) => x.Id == msg.PlayerId);
			int num2 = Array.FindIndex(theirs, (Player x) => x.Id == msg.OfferedId);
			if (num < 0 || num2 < 0 || game.Day > msg.Day + 5)
			{
				Decide231(Mail231(msg,"expiredSwap"));
				return;
			}
			Form form = new Form();
			form.Text = "Контрпредложение · " + msg.Sender;
			form.Font = Font;
			form.ClientSize = new Size(610, 520);
			form.StartPosition = FormStartPosition.CenterParent;
			Form form2 = form;
			Func<Player, string> selector = (Player p) => p.Name + " · " + p.Position + " · " + game.VisibleWage41(p) + " млн ₽";
			ComboBox give = Choice(ours.Select(selector).ToArray());
			ComboBox get = Choice(theirs.Select(selector).ToArray());
			LabelAt(form2, "Отдаём", 14, 12, 100, 26);
			Place(form2, give, 119, 12, 426, 32);
			give.SelectedIndex = num;
			LabelAt(form2, "Получаем", 14, 55, 102, 26);
			Place(form2, get, 119, 55, 426, 32);
			get.SelectedIndex = num2;
			ComboBox payer = Choice(new string[2] { "Доплачиваем мы", "Доплачивает соперник" });
			Place(form2, payer, 14, 100, 245, 32);
			NumericUpDown amount = Number(0, Math.Max(0, Math.Max(game.Cash[game.Club], game.Cash[seller])));
			Place(form2, amount, 273, 100, 125, 32);
			LabelAt(form2, "млн ₽", 408, 101, 110, 28);
			LinkLabel preview = new LinkLabel();
			PlaceLinkedText(form2, preview, 14, 144, 530, 48);
			var impact=LabelAt(form2,"",14,197,576,165);
            Action redraw = delegate
			{
                int pay=(payer.SelectedIndex==0?1:-1)*(int)amount.Value;
                impact.Text=game.Preview41(theirs[get.SelectedIndex],ours[give.SelectedIndex],0,0,0,pay);
				SetLinkedText(preview, "Сравнить · " + ours[give.SelectedIndex].Name + "  /  " + theirs[get.SelectedIndex].Name);
			};
			give.SelectedIndexChanged += delegate
			{
				redraw();
			};
			get.SelectedIndexChanged += delegate
			{
				redraw();
			};
			amount.ValueChanged+=(s,e)=>redraw();payer.SelectedIndexChanged+=(s,e)=>redraw();
            redraw();
			Label note = LabelAt(form2, "До согласования исходное предложение остаётся в силе.", 14, 370, 570, 92);
			Button send = ActionAt(form2, "Отправить контрпредложение", 14, 469, 330, delegate
			{
			});
			send.Click += delegate
			{
                note.Text=Decide231(Package231(seller,new[]{theirs[get.SelectedIndex]},new[]{ours[give.SelectedIndex]},
                    (payer.SelectedIndex==0?1:-1)*(int)amount.Value,msg).Confirmed());
				if (!string.IsNullOrEmpty(msg.Resolution))
				{
					send.Enabled = false;
				}
			};
			ShowDesk(form2, delegate
			{
				if (!string.IsNullOrEmpty(msg.Resolution))
				{
					note.Text = msg.Resolution;
					send.Enabled = false;
				}
			});
		}

		private void DisposeNotifications()
		{
            if(noticeOwner!=null){noticeOwner.NotifyAward=null;noticeOwner.NewAward=null;noticeOwner=null;}
			notifications.Clear();
			if (notice != null)
			{
				notice.Close();
			}
			foreach (Font value in linkFonts.Values)
			{
				value.Dispose();
			}
			linkFonts.Clear();
		}

		private void EnqueueAward(int id)
		{
			if (!base.IsDisposed && !base.Disposing && base.IsHandleCreated)
			{
				notifications.Enqueue(id);
				if (notice == null)
				{
					DisplayAward();
				}
			}
		}

		private void DisplayAward()
		{
			if (notice != null || notifications.Count == 0 || base.IsDisposed || base.Disposing)
			{
				return;
			}
			int num = notifications.Dequeue();
			string[] array = Career.Awards[num - 1];
			AwardNotice toast = (notice = new AwardNotice
			{
				FormBorderStyle = FormBorderStyle.None,
				ShowInTaskbar = false,
				StartPosition = FormStartPosition.Manual,
				BackColor = Color.FromArgb(14, 46, 68),
				ClientSize = new Size(408, 113),
				Font = Font
			});
			Image[] array2 = MedalArt.Sheets();
			Image badge;
			try
			{
				badge = MedalArt.Icon(num, array[3], true, array2);
			}
			finally
			{
				Image[] array3 = array2;
				foreach (Image image in array3)
				{
					if (image != null)
					{
						image.Dispose();
					}
				}
			}
			PictureBox pictureBox = new PictureBox();
			pictureBox.Location = new Point(9, 14);
			pictureBox.Size = new Size(84, 84);
			pictureBox.Image = badge;
			pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
			PictureBox pictureBox2 = pictureBox;
			Label label = new Label();
			label.Text = "ДОСТИЖЕНИЕ ПОЛУЧЕНО";
			label.AutoEllipsis = true;
			label.ForeColor = Color.Gold;
			label.Bounds = new Rectangle(101, 12, 298, 23);
			Label label2 = label;
			Label label3 = new Label();
			label3.Text = array[1];
			label3.ForeColor = Color.White;
			label3.AutoEllipsis = true;
			label3.Bounds = new Rectangle(101, 37, 295, 68);
			Label label4 = label3;
			toast.Controls.AddRange(new Control[3] { pictureBox2, label2, label4 });
			Form form = Form.ActiveForm;
			if (form == null || form.IsDisposed || !form.Visible || form is AwardNotice)
			{
				form = this;
			}
			Rectangle workingArea = Screen.FromControl(form).WorkingArea;
			toast.Location = new Point(Math.Max(workingArea.Left, Math.Min(form.Right, workingArea.Right) - toast.Width - 16), Math.Max(workingArea.Top, Math.Min(form.Bottom, workingArea.Bottom) - toast.Height - 18));
			Timer duration = new Timer
			{
				Interval = 3900
			};
			duration.Tick += delegate
			{
				toast.Close();
			};
			toast.Click += delegate
			{
				toast.Close();
			};
			foreach (Control control in toast.Controls)
			{
				control.Click += delegate
				{
					toast.Close();
				};
			}
			toast.FormClosed += delegate
			{
				duration.Dispose();
				badge.Dispose();
				notice = null;
				if (notifications.Count > 0 && base.IsHandleCreated && !base.Disposing)
				{
					BeginInvoke(new Action(DisplayAward));
				}
			};
			toast.Show();
			duration.Start();
		}

		private void BuildAgenda()
		{
			Place(menu21, nextFixture, 17, 76, 329, 49);
            windows14=ActionAt(menu21,"Окна   F6",348,83,98,delegate{WindowList14(windows14);});
            windows14.AccessibleDescription="Список открытых окон · F6";
			decisions = ActionAt(menu21, "Входящие", 455, 83, 204, delegate
			{
				mailCategory.SelectedIndex = 0;
				ClubMessage priority = OrderedDecisions().FirstOrDefault() ??
                    letters.Items.Cast<ListViewItem>().Select(row=>row.Tag as ClubMessage).FirstOrDefault(m=>m!=null && !m.Seen);
				ListViewItem listViewItem = letters.Items.Cast<ListViewItem>().FirstOrDefault((ListViewItem i) => i.Tag == priority);
				if (listViewItem != null)
				{
					listViewItem.Selected = true;
					listViewItem.Focused = true;
					listViewItem.EnsureVisible();
                }
                pages.SelectedTab = inbox;
            });
            ActionAt(menu21, "Календарь", 670, 83, 137, delegate
			{
				if(game.HasNhl82)Overview24();else if(game.Lower7(game.Club))OpenLicensing7(2);else OpenLeague();
			});
			ActionAt(menu21, "До ближайшего события", 816, 83, 209, delegate
			{
				RunCalendar(this, null);
			});
		}

		private IEnumerable<ClubMessage> OrderedDecisions()
		{
			return from m in game.Decisions()
				orderby (!(m.Subject == "Конкуренция за игрока")) ? ((m.Subject == "Предложение обмена") ? 1 : 2) : 0, m.Day
				select m;
		}

		private void RefreshAgenda()
		{
			advanceDay.Text = Running14?"Только просмотр":(game.PendingFixtures ? "Играть сегодня" : "Следующий день");
			Fixture fixture = game.NextClubGame();
            nextFixture.Text=fixture==null?"Следующий матч пока не назначен":
                (fixture.Day==game.Day?"Сегодня":game.DateOf(fixture.Day))+"   ·   "+
                (game.Leagues!=null?game.LeagueName7(game.Club)+"   ·   ":"")+
                (fixture.Home==game.Club?"Дома":"В гостях")+"\r\n"+
                "Соперник · "+Hockey.Clubs[fixture.Home==game.Club?fixture.Away:fixture.Home];
            RefreshTasks26();
            pending21=game.Decisions().Count();
            InboxButton21(game.Inbox.Count(m=>!m.Seen));
		}

		private async void ManualDay(IWin32Window owner)
		{
			if (!Running14)
			{
				if(game.PauseDraft84()!=null){OpenDraft84();return;}
                if(Nhl82.Is(game.Club) && game.RegistrationForAdvance15(game.Club) is string issue){Desk14.Note(owner,issue,"Заявка НХЛ");OpenCap82();return;}
				day14=true;
                BusyState14();
                try
                {
                    await game.AdvanceAsync(create=>ViewOfficial(owner,create));
                    CommitDay14();
                }
                catch(Exception ex)
                {
                    FinishBusyDesk();
                    Desk14.Note(this,ex.Message,"Не удалось завершить день");
                }
			}
		}

		private async void RunCalendar(IWin32Window owner, int? target)
		{
			if(Running14){Writable14();return;}
			int end = target ?? (Career.August(game.SeasonYear + 1) + 65);
			if (end <= game.Day)
			{
				Desk14.Note(owner, "Выберите будущую дату этого сезона.", "Календарь");
				return;
			}
			Form f = new Form
			{
				Text = (target.HasValue ? ("Автосимуляция до " + game.DateOf(end)) : "До ближайшего события"),
				ClientSize = new Size(500, 145),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent,
				FormBorderStyle = FormBorderStyle.FixedDialog,
				MaximizeBox = false,
				MinimizeBox = false
			};
			try
			{
				Timer timer = new Timer
				{
					Interval = 15
				};
				try
				{
					Label status = new Label
					{
						Dock = DockStyle.Fill,
						Padding = new Padding(12),
						TextAlign = ContentAlignment.MiddleLeft
					};
					ProgressBar bar = new ProgressBar
					{
						Dock = DockStyle.Top,
						Minimum = game.Day,
						Maximum = end,
						Value = game.Day
					};
					Button done = new Button
					{
						Dock = DockStyle.Bottom,
						Height = 36,
						Text = "Остановить после игрового дня"
					};
					string reason = null;
					int first = game.Day;
                    bool ended=false;
                    Action finish=()=>{
                        if(ended)return;
                        ended=true;
                        timer.Stop();
                        if(game.Day!=first)CommitDay14();
                        else FinishBusyDesk();
                    };
					f.Controls.Add(status);
					f.Controls.Add(bar);
					f.Controls.Add(done);
					Action paint = delegate
					{
						bar.Value = game.Day;
						status.Text = game.DateOf(game.Day) + "   ·   " + Hockey.Clubs[game.Club] + "\r\n" + (reason ?? "Лига играет. Действуют текущие настройки клуба.");
					};
					done.Click += delegate
					{
						f.Close();
					};
					timer.Tick += delegate
					{
                        try
                        {
                        if(game.PauseDraft84()!=null)reason=game.PauseDraft84();
                        else if(Nhl82.Is(game.Club) && game.RegistrationForAdvance15(game.Club) is string issue)reason="Проверьте заявку НХЛ. "+issue;
                        else if (target.HasValue)
						{
							game.AdvanceToward(end);
						}
						else
						{
							reason = game.AdvanceToEvent();
						}
                        }
                        catch(Exception ex)
                        {
                            timer.Stop();
                            reason="Расчёт остановлен. "+ex.Message;
                        }
						if (game.Day == end && reason == null)
						{
							reason = (game.PendingFixtures ? "Матчи на сегодня ещё не сыграны. Нажмите «Играть сегодня»." : "Выбранная дата достигнута.");
						}
						if (reason != null)
						{
							timer.Stop();
							done.Text = "Вернуться в клуб";

						}
						else if ((game.Day - first) % 14 == 0)
						{
							try
							{
								Saves.Write(game, activeSave);
							}
							catch (IOException ex)
							{
								reason = "Автосохранение не удалось. " + ex.Message;
							}
							catch (UnauthorizedAccessException ex2)
							{
								reason = "Автосохранение не удалось. " + ex2.Message;
							}
							if (reason != null)
							{
								timer.Stop();
								done.Text = "Вернуться в клуб";
							}
						}
						paint();
                        if(reason!=null)finish();
					};
					f.Shown += delegate
					{
						paint();
						timer.Start();
					};
					f.FormClosing += delegate
					{
						timer.Stop();
					};
					await RunBusyDesk(f);
                    finish();
				}
				finally
				{
					if (timer != null)
					{
						((IDisposable)timer).Dispose();
					}
				}
			}
			finally
			{
				if (f != null)
				{
					((IDisposable)f).Dispose();
				}
			}
		}

		private static string FoldName(string s)
		{
			return s.ToLowerInvariant().Replace('ё', 'е');
		}

		private void PlaceLinkedText(Control parent, LinkLabel label, int x, int y, int w, int h)
		{
			var scroll = new FlowLayoutPanel
			{
				FlowDirection = FlowDirection.TopDown,
				WrapContents = false,
				AutoScroll = true
			};
			Place(parent, scroll, x, y, w, h);
			AttachLinkedBlock(scroll, label);
			scroll.SizeChanged += delegate
			{
				foreach (LinkLabel part in scroll.Controls)
					part.MaximumSize = LinkedBlockWidth(scroll);
			};
		}

		private static Size LinkedBlockWidth(Control scroll)
		{
			return new Size(Math.Max(80, scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 3), 0);
		}

		private void AttachLinkedBlock(Control scroll, LinkLabel label)
		{
			label.AutoSize = true;
			label.UseMnemonic = false;
			label.LinkColor = blue;
			label.Margin = Padding.Empty;
			label.MaximumSize = LinkedBlockWidth(scroll);
			scroll.Controls.Add(label);
			label.LinkClicked += delegate(object s, LinkLabelLinkClickedEventArgs e)
			{
				OpenEntity(label.FindForm(), e.Link.LinkData);
			};
		}

		private void SetLinkedText(LinkLabel label, string value, bool linkEntities = true, ClubMessage message = null)
		{
			Player[] array = ((message == null) ? new Player[0] : (from id in (message.Package42?.Ids ?? new string[2] { message.PlayerId, message.OfferedId }).Where((string id) => !string.IsNullOrEmpty(id)).Distinct()
				select game.Players.Find((Player x) => x.Id == id) into p
				where p != null
				select p).ToArray());
			Player[] array2 = array;
			foreach (Player player in array2)
			{
				if (!FoldName(value).Contains(FoldName(player.Name)))
				{
					value = value + "\r\nУчастник · " + player.Name;
				}
			}
			if (game == null || !linkEntities)
			{
				RenderLinkedBlocks(label, value, new List<Tuple<int, int, object>>());
				return;
			}
			string text = FoldName(value);
			List<Tuple<int, int, object>> hits = new List<Tuple<int, int, object>>();
			Action<string, object> action = delegate(string name, object target)
			{
				if (!string.IsNullOrWhiteSpace(name))
				{
					string text5 = FoldName(name);
					int startIndex = 0;
					while ((startIndex = text.IndexOf(text5, startIndex, StringComparison.Ordinal)) >= 0)
					{
						int num8 = startIndex + text5.Length;
						if ((startIndex == 0 || !char.IsLetterOrDigit(text[startIndex - 1])) && (num8 == text.Length || !char.IsLetterOrDigit(text[num8])))
						{
							hits.Add(Tuple.Create(startIndex, text5.Length, target));
						}
						startIndex += text5.Length;
					}
				}
			};
			Player[] array3 = array;
			foreach (Player player2 in array3)
			{
				action(player2.Name, player2);
			}
			foreach (StaffCandidate item in game.Graduates.Where((StaffCandidate x) => x.ReadyYear <= game.SeasonYear))
			{
				action(item.Name, item);
			}
			foreach (Player item2 in game.Players.Concat(game.Farm))
			{
				action(item2.Name, item2);
			}
			foreach (StaffCandidate item3 in game.PeopleMarket)
			{
				action(item3.Name, item3);
			}
			foreach (int team in game.Offices7)
			{
				action(Hockey.Clubs[team], team);
			}
			if (message != null)
			{
				object[] source = game.Players.Concat(game.Farm).Cast<object>().Concat(game.PeopleMarket.Where((StaffCandidate c) => !c.Name.Contains(" · ")))
					.ToArray();
				foreach (IGrouping<string, object> group in from p in source
					group p by FoldName(((p is Player) ? ((Player)p).Name : ((StaffCandidate)p).Name).Split(' ').Last()))
				{
					if (group.Key.Length < 4)
					{
						continue;
					}
					bool flag = group.Key.EndsWith("ов") || group.Key.EndsWith("ев") || group.Key.EndsWith("ин");
					if (!text.Contains(group.Key))
					{
						continue;
					}
					object obj = array.FirstOrDefault((Player p) => group.Contains(p));
					if (obj == null && group.Count() == 1)
					{
						obj = group.First();
					}
					if (obj == null)
					{
						continue;
					}
					action(group.Key, obj);
					if (flag)
					{
						string[] array4 = new string[4] { "а", "у", "ым", "е" };
						foreach (string text2 in array4)
						{
							action(group.Key + text2, obj);
						}
					}
				}
			}
			string[] array5 = new string[9] { "Северсталь|Северстали|Северсталью", "Локомотив|Локомотива|Локомотивом|Локомотиву", "Ак Барс|Ак Барса|Ак Барсом|Ак Барсу", "Лада|Лады|Ладой|Ладе", "Сибирь|Сибири|Сибирью", "Салават Юлаев|Салавата Юлаева|Салаватом Юлаевым", "Шанхайские Драконы|Шанхайских Драконов|Шанхайскими Драконами", "Динамо Москва|Динамо Мск", "Динамо Минск|Динамо Мн" };
			foreach (string text3 in array5)
			{
				string[] array6 = text3.Split('|');
				int num5 = Array.IndexOf(Hockey.Clubs, array6[0]);
				if (num5 < 0)
				{
					continue;
				}
				foreach (string item4 in array6.Skip(1))
				{
					action(item4, num5);
				}
			}
			foreach (int item5 in Hockey.Teams.Where((int i) => new string[9] { "Спартак", "Авангард", "Адмирал", "Амур", "Барыс", "Металлург", "Трактор", "Нефтехимик", "Автомобилист" }.Contains(Hockey.Clubs[i])))
			{
				string[] array7 = new string[4] { "а", "у", "ом", "е" };
				foreach (string text4 in array7)
				{
					action(Hockey.Clubs[item5] + text4, item5);
				}
			}
			int num7 = 0;
			var links = new List<Tuple<int, int, object>>();
			foreach (Tuple<int, int, object> item6 in from h in hits
				orderby h.Item1, h.Item2 descending
				select h)
			{
				if (item6.Item1 >= num7)
				{
					links.Add(item6);
					num7 = item6.Item1 + item6.Item2;
				}
			}
			RenderLinkedBlocks(label, value, links);
		}

		// GDI+ cannot measure more than 32 character ranges per LinkLabel.
		// Long August news feeds can contain hundreds of links. Split between
		// paragraphs where possible, keeping every character and target.
		private void RenderLinkedBlocks(LinkLabel label, string value, List<Tuple<int, int, object>> links)
		{
			const int limit = 30;
			var scroll = label.Parent;
			scroll.SuspendLayout();
			try
			{
				while (scroll.Controls.Count > 1)
					scroll.Controls[scroll.Controls.Count - 1].Dispose();
				int start = 0, index = 0;
				do
				{
					int next = Math.Min(index + limit, links.Count);
					int end = value.Length;
					if (next < links.Count)
					{
						end = links[next].Item1;
						int line = value.LastIndexOf('\n', end - 1, end - start);
						if (line >= links[index].Item1)
						{
							end = line + 1;
							while (next > index && links[next - 1].Item1 >= end) next--;
						}
					}
					var part = start == 0 ? label : new LinkLabel();
					if (part != label) AttachLinkedBlock(scroll, part);
					part.Links.Clear();
					part.Text = value.Substring(start, end - start);
					while (index < next)
					{
						var link = links[index++];
						part.Links.Add(link.Item1 - start, link.Item2, link.Item3);
					}
					start = end;
				} while (start < value.Length);
			}
			finally { scroll.ResumeLayout(true); }
		}

		private void OpenEntity(Form owner, object target)
		{
			StaffCandidate coach = target as StaffCandidate;
			if (coach != null)
			{
				CoachCard coachCard = string.IsNullOrEmpty(coach.FromId) ? CoachCard.Find(coach.Name) : null;
				if (coachCard != null)
				{
					OpenCoachCard(coachCard);
					return;
				}
				Form form = new Form();
				form.Text = coach.Name;
				form.Font = Font;
				form.ClientSize = new Size(500, 245);
				form.MinimumSize = new Size(410, 240);
				Form form2 = form;
				StaffContract staffContract = game.StaffDeals.FirstOrDefault((StaffContract d) => d.Name == coach.Name);
				TextBox textBox = new TextBox();
				textBox.Dock = DockStyle.Fill;
				textBox.ReadOnly = true;
				textBox.Multiline = true;
				textBox.BackColor = Color.White;
				textBox.ScrollBars = ScrollBars.Vertical;
				TextBox textBox2 = textBox;
				form2.Padding = new Padding(12);
				form2.Controls.Add(textBox2);
				if(coach.Role!=5)form2.Controls.Add(CoachJobsButton9(coach));
				if (coach.FromId != null)
				{
					Button button = new Button();
					button.Dock = DockStyle.Bottom;
					button.Height = 38;
					button.Text = "Статистика игровой карьеры";
					Button button2 = button;
					button2.Click += delegate
					{
						OpenPlayerHistory(game.FindPro(coach.FromId));
					};
					form2.Controls.Add(button2);
				}
				textBox2.Text = coach.Name + "\r\n" + StaffCandidate.Roles[coach.Role] + " • " + game.Grade(coach) + "/100\r\n" + ((staffContract != null) ? (Hockey.Clubs[staffContract.Club] + " до " + game.DateOf(staffContract.Until)) : ((coach.ReadyYear > game.SeasonYear) ? ("Стажировка до " + coach.ReadyYear) : "Рынок штаба")) + "\r\n\r\n" + Career.SpecialtyNote41(coach) + "\r\n" + game.Evaluation(coach);
				string background=StaffPool18.Background(coach);
				string growth=game.Development18(coach.Name,game.Club);
				if(growth.Length>0)textBox2.AppendText("\r\n\r\n"+growth);
				if(background.Length>0)textBox2.AppendText("\r\n"+background);
				ShowDesk(form2);
			}
			else
			{
				Player player = target as Player;
				if (player != null)
				{
					OpenProfile(player, owner);
				}
				else if (target is int && (int)target >= 0)
				{
					OpenClub((int)target, owner);
				}
			}
		}

		private void OpenClub(int clubId, Form owner)
		{
			Form f = new Form
			{
				Text = Hockey.Clubs[clubId] + " · клуб",
				ClientSize = new Size(680, 460),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			SortableTable rosterList = new SortableTable
			{
				Dock = DockStyle.Fill
			};
			SetupTable(rosterList);
			rosterList.Columns.Add("Хоккеист", 215);
			rosterList.Columns.Add("Амплуа", 130);
			rosterList.Columns.Add("Уровень", 80);
			rosterList.Columns.Add(Nhl82.Is(clubId)?"Под потолком, млн USD":"Оклад, млн ₽", 207);
			AddPlayerColumns41(rosterList, 2);
			TrackTable41(rosterList, "club");
			Button button = new Button();
			button.Text = "Карточка выбранного игрока";
			button.Dock = DockStyle.Bottom;
			button.Height = 34;
			Button button2 = button;
			button2.Click += delegate
			{
				OpenProfile(SelectedFrom(rosterList), f);
			};
			f.Controls.Add(button2);
			var clubHistory=new Button {Text="История клуба",Dock=DockStyle.Bottom,Height=34};
			clubHistory.Click+=(s,e)=>HistoryWindow5(3,clubId);
			f.Controls.Add(clubHistory);
            if(game.World73 && clubId!=game.Club)
            {
                var bid=Look73.Button("Переговоры",true);bid.Dock=DockStyle.Bottom;
                rosterList.SelectedIndexChanged+=(s,e)=>{
                    var target=SelectedFrom(rosterList);
                    bid.Enabled=target!=null;
                    bid.Text=target==null?"Выберите хоккеиста":OfferIssue36(target)??DealCaption36(target);
                };
                bid.Click+=(s,e)=>OpenNegotiation36(SelectedFrom(rosterList));f.Controls.Add(bid);
            }
			Label header = new Label
			{
				Dock = DockStyle.Top,
				Height = 78,
				Padding = new Padding(8)
			};
			Action action = delegate
			{
				Player player = SelectedFrom(rosterList);
				rosterList.BeginUpdate();
				rosterList.Items.Clear();
				foreach (Player item in from p in (game.World73 && game.Lower7(clubId)?game.LowerRoster7(Registry7.VId(clubId)):game.Players.Where(x=>x.Team==clubId))
                    where !p.Retired
					orderby game.Mid36(p) descending, p.Name
					select p)
				{
					ListViewItem listViewItem = new ListViewItem(new string[4]
					{
						item.Name,
						PositionLabel(item),
						game.PublicRating82(item),
						game.RosterPay14(item)
					})
					{
						Tag = item
					};
					AddPlayerInfo41(listViewItem, item);
					rosterList.Items.Add(listViewItem);
					listViewItem.Selected = item == player;
				}
				rosterList.EndUpdate();
				TableRow tableRow = game.ClubRow7(clubId,game.SeasonYear);
				header.Text = game.LeagueName7(clubId)+"  /  "+Hockey.Clubs[clubId] + "   ·   " + game.HeadName(clubId) + "   ·   " + Hockey.Styles[game.SystemFor(clubId)] + "\r\nМатчи " + tableRow.Played + "   ·   очки " + tableRow.Points + "   ·   шайбы " + tableRow.For + "–" + tableRow.Against + (Nhl82.Is(clubId)?"\r\n"+Nhl82.Division(clubId):clubId!=game.Club?"":"\r\nПлатёжная ведомость " + game.Payroll(clubId) + " млн ₽   ·   запас " + (game.Cap73(clubId) - game.Payroll(clubId)) + " млн ₽");
			};
			action();
			f.Controls.Add(rosterList);
			f.Controls.Add(header);
			ShowDesk(f, action);
		}

		private void InitNavigation(TabControl tabs, Panel bar)
		{
			pages = tabs;
			back = ActionAt(bar, "←", 6, 18, 38, delegate
			{
				Navigate(-1);
			});
			forward = ActionAt(bar, "→", 47, 18, 38, delegate
			{
				Navigate(1);
			});
			back.AccessibleName = "Назад";
			forward.AccessibleName = "Вперёд";
			pages.SelectedIndexChanged += delegate
			{
                RecordVisit();
                FillStatistics21();
                // AutoScroll can otherwise follow the first focused button to the far right.
                if(IsHandleCreated && (viewport.HorizontalScroll.Visible || viewport.VerticalScroll.Visible))
                    BeginInvoke(new Action(()=>{if(!IsDisposed)viewport.AutoScrollPosition=Point.Empty;}));
            };
            RecordVisit();
			Application.AddMessageFilter(this);
		}

		private void RecordVisit()
		{
			if (!jumping && pages.SelectedTab != null && (visit < 0 || visits[visit] != pages.SelectedTab))
			{
				visits.RemoveRange(visit + 1, visits.Count - visit - 1);
				visits.Add(pages.SelectedTab);
				visit++;
			}
			back.Enabled = visit > 0;
			forward.Enabled = visit >= 0 && visit + 1 < visits.Count;
		}

		private void ResetVisits()
		{
			if (pages != null)
			{
				visits.Clear();
				visit = -1;
				RecordVisit();
			}
		}

		private void Navigate(int move)
		{
			int num = visit + move;
			if (num >= 0 && num < visits.Count)
			{
				jumping = true;
				try
				{
					visit = num;
					pages.SelectedTab = visits[visit];
				}
				finally
				{
					jumping = false;
				}
				RecordVisit();
			}
		}

		public bool PreFilterMessage(ref Message msg)
		{
            if(msg.Msg==256 && msg.WParam.ToInt32()==(int)Keys.F6 && game!=null)
            {
                var source=Control.FromChildHandle(msg.HWnd)?.FindForm() ?? Form.ActiveForm;
                if(source==this || Desks.Contains(source)){WindowList14(source);return true;}
            }
            if (Form.ActiveForm != this || pages == null)
			{
				return false;
			}
			if (msg.Msg == 523 || msg.Msg == 524)
			{
				int num = (int)((msg.WParam.ToInt64() >> 16) & 0xFFFF);
				if (num == 1 || num == 2)
				{
					if (msg.Msg == 524)
					{
						Navigate((num != 1) ? 1 : (-1));
					}
					return true;
				}
			}
			if (msg.Msg == 793)
			{
				int num2 = (int)((msg.LParam.ToInt64() >> 16) & 0xFFF);
				if (num2 == 1 || num2 == 2)
				{
					Navigate((num2 != 1) ? 1 : (-1));
					return true;
				}
			}
			return false;
		}

		protected override void WndProc(ref Message msg)
		{
			if (msg.Msg == 793 && pages != null && Form.ActiveForm == this)
			{
				int num = (int)((msg.LParam.ToInt64() >> 16) & 0xFFF);
				if (num == 1 || num == 2)
				{
					Navigate((num != 1) ? 1 : (-1));
					msg.Result = new IntPtr(1);
					return;
				}
			}
			base.WndProc(ref msg);
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keys)
		{
			switch (keys)
			{
			case Keys.Control | Keys.D0:
                zoom.SelectedIndex=1;
                viewport.AutoScrollPosition=Point.Empty;
                pinned21.AutoScrollPosition=Point.Empty;
                return true;
            case Keys.BrowserBack:
			case Keys.Left | Keys.Alt:
				Navigate(-1);
				return true;
			case Keys.BrowserForward:
			case Keys.Right | Keys.Alt:
				Navigate(1);
				return true;
			case Keys.Escape:
				if (pages != null)
				{
					OpenCareerMenu();
					return true;
				}
				break;
			}
			Control control = Control.FromHandle(msg.HWnd);
			if (pages != null && !(control is TextBoxBase) && !(control is NumericUpDown) && (control == null || !(control.Parent is NumericUpDown)))
			{
				int num = (int)((keys >= Keys.D0 && keys <= Keys.D9) ? (keys - 48) : ((keys >= Keys.NumPad0 && keys <= Keys.NumPad9) ? (keys - 96) : (Keys.Modifiers | Keys.KeyCode)));
				if (num >= 0)
				{
					int num2 = (num + 9) % 10;
					if (num2 < pages.TabCount)
					{
						pages.SelectedIndex = num2;
						return true;
					}
				}
			}
			return base.ProcessCmdKey(ref msg, keys);
		}

		private void ApproachPlayer(Player p)
		{
			if (p == null || p.Team == game.Club)
			{
				return;
			}
			if(!game.Domestic82(game.Club,p)){OpenInternational85(p.Id);return;}
            if(Nhl82.Is(p.Team)){OpenTrade82(p.Id);return;}
            ResetMarket();
			pages.SelectedTab = pages.TabPages[1];
			foreach (ListViewItem item in players.Items)
			{
				item.Selected = item.Tag as Player == p;
			}
			if (players.SelectedItems.Count > 0)
			{
				players.SelectedItems[0].EnsureVisible();
			}
			Defaults();
			Details();
			wage.Focus();
		}

		private void OpenScoutMarket()=>OpenScoutTab36(0);

		private void RefreshEmployed()
		{
			ScoutProfile currentScout = CurrentScout;
			ScoutProfile[] array = ScoutProfile.Market.Where((ScoutProfile x) => game.EmployedThrough(x) > game.Day).ToArray();
			specialists.Items.Clear();
			specialists.Items.AddRange(array);
			specialists.SelectedItem = (array.Contains(currentScout) ? currentScout : (from x in array
				orderby game.Working(x) != null, x.Span
				select x).FirstOrDefault());
		}

		private string MatchForecast(PeriodGame m)
		{
			if(!TesterView21.Enabled)return "";
            if(m.Day!=game.Day)return "Прогноз до матча в архиве не сохранён.";
            SideProfile Estimate(int side)
            {
                var team=m.TeamAt(side);
                var people=m.Squad.Where(x=>x.Side==side).Select(x=>game.FindPro(x.Id)).Where(x=>x!=null).ToArray();
                return Projection.Preview9(game,team,m.Systems?[side]??game.SystemFor(team),
                    people.FirstOrDefault(x=>x.Position=="Вратарь"),game.Club,people);
            }
            MatchOdds matchOdds=Career.Forecast(Estimate(0),Estimate(1),true);
			return string.Format("За 60 минут   ·   хозяева {0:P0}   ·   ничья {1:P0}   ·   гости {2:P0}   ·   голы {3:F2} — {4:F2}", matchOdds.HomeWin, matchOdds.Draw, matchOdds.AwayWin, matchOdds.HomeGoals, matchOdds.AwayGoals);
		}

		private static string MatchFigures(PeriodGame m)
		{
			IEnumerable<string> values = Enumerable.Range(0, 2).Select(delegate(int side)
			{
				MatchPlayer[] source = m.Squad.Where((MatchPlayer p) => p.Side == side).ToArray();
				return Hockey.Clubs[m.TeamAt(side)] + "   ·   броски " + source.Sum((MatchPlayer p) => p.Shots) + "   ·   удаления " + m.Penalties[side] + "   ·   голы в большинстве " + m.PowerGoals[side] + "   ·   " + string.Join(", ", from p in source
					where p.Goalie && p.Played
					select p.Name + " · " + PositionStats.KeeperLine(new MatchPlayer[1] { p }));
			});
			return string.Join("\r\n", values);
		}

		private string MatchLineup(PeriodGame m)
		{
			IEnumerable<string> values = Enumerable.Range(0, 2).Select(delegate(int side)
			{
				IEnumerable<string> values2 = m.Squad.Where((MatchPlayer p) => p.Side == side).Select(delegate(MatchPlayer sk)
				{
					Player player = game.FindPro(sk.Id);
					string text2 = ((!sk.Goalie) ? (sk.Defender ? ("Пара " + (1 + sk.Order / 2)) : ("Тройка " + (1 + sk.Order / 3))) : (sk.Played ? "Стартовый вратарь" : "Запасной вратарь"));
					return text2 + "   ·   №" + sk.Jersey + " " + sk.Name + (game.CountsAt64(m.TeamAt(side),player) ? " · легионер" : "") + string.Format("   ·   усталость {0:F0}/100   ·   {1}", player.Fatigue, Career.FormNames[player.FormTier()]);
				});
				MatchPlayer[] array = m.Squad.Where((MatchPlayer sk) => sk.Side == side && game.CountsAt64(m.TeamAt(side),game.FindPro(sk.Id))).ToArray();
				string text = (game.QuotaApplies64(m.TeamAt(side)) ? ("Легионеры " + array.Length + " из " + 5 + "  ·  Вратари " + array.Count((MatchPlayer sk) => sk.Goalie) + (" из "+game.KeeperLimit64(m.TeamAt(side)))) : "Российский лимит не действует");
				return Hockey.Clubs[m.TeamAt(side)] + "   ·   " + Hockey.Styles[m.Systems[side]] + "\r\n" + text + "\r\n" + string.Join("\r\n", values2);
			});
			return string.Join("\r\n\r\n", values);
		}

		private Size MatchWindowSize()
		{
			Rectangle workingArea = Screen.FromControl(this).WorkingArea;
			return new Size(Math.Max(720, Math.Min(1400, workingArea.Width - 64)), Math.Max(480, Math.Min(1120, workingArea.Height - 78)));
		}

		private async Task<PeriodGame> ViewOfficial(IWin32Window owner, Func<string, PeriodGame> lineup)
		{
			// The simulation is suspended on the UI thread after morning transactions.
            // Refresh the roster before opening the viewer, without advancing or saving.
            Sync14(Selected?.Id);
            PeriodGame match = lineup(game.NextStartingGoalie);
			Form f = new Form
			{
				Text = (Nhl82.Is(match.Home)?Nhl82.Stage(match.Stage):game.Lower7(match.Home)?(match.Stage==1?"ВХЛ":"Кубок Петрова"):Career.StageName(match.Stage)) + " · " + game.DateOf(game.Day) + " · При закрытии матч будет доигран автоматически",
				ClientSize = MatchWindowSize(),
				MinimumSize = new Size(675, 460),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			try
			{
				Timer timer = new Timer
				{
					Interval = 200
				};
				try
				{
					var pace = new IceClock(timer);
					Label heading = new Label
					{
						Dock = DockStyle.Top,
						AutoEllipsis = true,
						BackColor=ClubUi.Ink,ForeColor=Color.White,
                        TextAlign=ContentAlignment.MiddleLeft,
                        Height = Font.Height*(TesterView21.Enabled?3:2)+8,
						Padding = new Padding(8, 2, 0, 0)
					};
					Label stats = new Label
					{
						Dock = DockStyle.Top,
						AutoEllipsis = true,
						Height = Font.Height*4+4,
                        BackColor=ClubUi.Paper, ForeColor=ClubUi.Ink,
						Padding = new Padding(8, 2, 0, 0)
					};
					SplitContainer panel = new SplitContainer
					{
						Dock = DockStyle.Fill,
						Size = new Size(1080, 360),
						SplitterDistance = 380
					};
					MatchReportBox body = new MatchReportBox();
					MatchIceView ice = new MatchIceView(game)
					{
						Dock = DockStyle.Fill
					};
					panel.Panel1.Controls.Add(body);
					panel.Panel2.Controls.Add(ice);
					FlowLayoutPanel actions = new FlowLayoutPanel
					{
						Dock = DockStyle.Bottom,
						Height = Math.Max(76,Font.Height*3+16),
                        BackColor=ClubUi.Paper,
						AutoScroll = true
					};
					Player[] keepers = (game.World73 && game.Lower7(game.Club)?game.Eligible73(game.Club):game.Players.Where(p=>p.Team==game.Club))
                    .Where(p=>p.Position=="Вратарь" && p.ReturnDay<=game.Day && (p.AffiliateId<=0 || p.AssignedDay<game.Day)).ToArray();
					ComboBox choose = Choice(new string[1] { "Вратарь · выбор тренера" }.Concat(keepers.Select((Player p) => p.Name + (game.CountsAt64(game.Club,p) ? " · Л" : ""))).ToArray());
					choose.Width = 176;
					choose.SelectedIndex = Array.FindIndex(keepers, (Player p) => p.Id == game.NextStartingGoalie) + 1;
					Button period = new Button
					{
						Text = "Смотреть период",
						AutoSize = true
					};
					Button quick = new Button
					{
						Text = "Быстрый результат",
						AutoSize = true
					};
					ComboBox shotView = Choice(new string[4] { "События", "Голы и моменты", "Броски по зонам", "Действия игроков" });
					shotView.Width = 193;
					shotView.DropDownWidth = 230;
					ComboBox speed = Choice(MatchSpeeds);
					speed.Width = 78;
					speed.SelectedIndex = 2;
					actions.Controls.AddRange(new Control[5] { choose, period, quick, shotView, speed });
					f.Controls.Add(panel);
					f.Controls.Add(stats);
					f.Controls.Add(heading);
					f.Controls.Add(actions);
					string forecast = MatchForecast(match);
					Action render = delegate
					{
						bool flag = match.Period >= 3;
						heading.Text = Hockey.Clubs[match.Home] + "   " + match.Score[0] + " : " + match.Score[1] + "   " + Hockey.Clubs[match.Visitors] + "     ·     " + (flag ? match.Outcome() : MatchPlayer.Clock(match.OfficialMs321/1000)) + (TesterView21.Enabled?"\r\n"+forecast:"");
						stats.Text = MatchFigures(match);
						int ms = MatchIntervals[speed.SelectedIndex];
						pace.Sync(match.Shootout ? Math.Max(950, ms * 3) : ms);
						ice.ShowShift(match, timer.Enabled ? pace : null);
						body.Display((shotView.SelectedIndex == 3) ? string.Join("\r\n", match.ActionSummary()) : ((shotView.SelectedIndex == 1) ? string.Join("\r\n", match.Moments()) : ((shotView.SelectedIndex == 2) ? string.Join("\r\n", match.ShotDetails()) : ((match.ClockSeconds == 0) ? MatchLineup(match) : string.Join("\r\n", match.Events)))), !flag && match.ClockSeconds > 0);
						choose.Enabled = match.ClockSeconds == 0 && !timer.Enabled;
						period.Enabled = !flag;
						period.Text = (timer.Enabled ? "Пауза" : (match.PlayingOvertime ? (match.Shootout?"Смотреть серию":"Смотреть овертайм") : "Смотреть период"));
						quick.Text = (flag ? "В клуб" : "Быстрый результат");
					};
					actions.Controls.Add(RinkButton(f, delegate
					{
						timer.Stop();
						render();
						return match;
					}));
					shotView.SelectedIndexChanged += delegate
					{
						render();
					};
					int acceptedKeeper=choose.SelectedIndex;
                    choose.SelectedIndexChanged += delegate
                    {
                        if(choose.SelectedIndex==acceptedKeeper)return;
                        try { match = lineup((choose.SelectedIndex == 0) ? null : keepers[choose.SelectedIndex - 1].Id); }
                        catch(InvalidOperationException ex) when(Nhl82.Is(match.Home) && match.Stage>1)
                        {
                            choose.SelectedIndex=acceptedKeeper;
                            Desk14.Note(f,ex.Message,"Заявка НХЛ");
                            return;
                        }
                        acceptedKeeper=choose.SelectedIndex;
						forecast = MatchForecast(match);
						render();
					};
					Broadcast broadcast = new Broadcast(f, game, () => match, timer, speed, actions, render);
					speed.SelectedIndexChanged += delegate { render(); };
					Action advance = delegate
					{
						int period2 = match.Period;
						broadcast.Before(match);
						match.Step(5, true);
						if (match.Period != period2)
						{
							timer.Stop();
						}
						broadcast.After(match);
						render();
					};
					timer.Tick += delegate { pace.Pulse(advance); };
					period.Click += delegate
					{
						if (timer.Enabled)
						{
							timer.Stop();
						}
						else
						{
							timer.Start();
						}
						render();
					};
					quick.Click += delegate
					{
						timer.Stop();
						if (match.Period >= 3)
						{
							f.Close();
						}
						else
						{
							while (match.NextPeriod())
							{
							}
							shotView.SelectedIndex = 1;
							render();
						}
					};
					f.FormClosing += delegate
					{
						timer.Stop();
						while (match.Period < 3 && match.NextPeriod())
						{
						}
					};
					render();
					MatchPageSettings(f, actions, ice, panel, "official", timer, render);
					await RunBusyDesk(f);
				}
				finally
				{
					if (timer != null)
					{
						((IDisposable)timer).Dispose();
					}
				}
			}
			finally
			{
				if (f != null)
				{
					((IDisposable)f).Dispose();
				}
			}
			return match;
		}

		private string TabKey(TabPage tab)
		{
			if(tab==stats21)return "statistics21";
            if(tab==matchTab)return TesterView21.Enabled?"office-8":"friendly21";
			return "office-" + pages.TabPages.IndexOf(tab);
		}

		private ToolPosition Setting(string page, int slot)
		{
			return game.PageTools.FirstOrDefault((ToolPosition x) => x.Page == page && x.Slot == slot);
		}

		private Button[] PageButtons(TabPage tab)
		{
			return (from b in tab.Controls.OfType<Button>()
				where b != decline && b != counter && !tasks26.Contains(b) && b!=all26 &&
                    b!=star26 && b!=options26 && b!=read26 && (TesterView21.Enabled || !diagnostic21.Contains(b))
				select b).ToArray();
		}

		private void ApplyOfficeTools()
		{
			if (pages == null || game == null)
			{
				return;
			}
			foreach (TabPage tabPage in pages.TabPages)
			{
				Button[] array = PageButtons(tabPage);
				for (int i = 0; i < array.Length; i++)
				{
					Button button = array[i];
					ToolPosition toolPosition = Setting(TabKey(tabPage), i);
					if (toolPosition != null && toolPosition.Hidden)
					{
						button.Visible = false;
						hiddenPageButtons.Add(button);
					}
					else if (hiddenPageButtons.Remove(button))
					{
						button.Visible = true;
					}
				}
			}
		}

		private Rectangle UserBounds(Control c, Rectangle bounds)
		{
			TabPage tabPage = c.Parent as TabPage;
			Button button = c as Button;
			if (tabPage == null || button == null || game == null || game.PageTools.Count == 0)
			{
				return bounds;
			}
			ToolPosition toolPosition = Setting(TabKey(tabPage), Array.IndexOf(PageButtons(tabPage), button));
			if (toolPosition != null)
			{
				bounds.Offset(toolPosition.X, toolPosition.Y);
			}
			return bounds;
		}

		private void ConfigurePage(Form owner, string key, Button[] buttons, Action apply, bool match)
		{
            var existing=Desks.FirstOrDefault(x=>x.Name=="PageSettings14" && x.Tag==owner);
            if(FocusDesk14(existing))return;
			Form f = new Form
			{
				Text = "Настройки страницы", Name="PageSettings14",Tag=owner,
				StartPosition = FormStartPosition.CenterParent,
				Font = Font,
				ClientSize = new Size(610, 380)
			};
			ListBox list = new ListBox
			{
				Dock = DockStyle.Fill
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Bottom;
			flowLayoutPanel.Height = 88;
			flowLayoutPanel.AutoScroll = true;
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			FlowLayoutPanel flowLayoutPanel3 = new FlowLayoutPanel();
			flowLayoutPanel3.Dock = DockStyle.Top;
			flowLayoutPanel3.Height = 90;
			flowLayoutPanel3.Visible = match;
			flowLayoutPanel3.AutoScroll = true;
			FlowLayoutPanel flowLayoutPanel4 = flowLayoutPanel3;
			f.Controls.Add(list);
			f.Controls.Add(flowLayoutPanel2);
			f.Controls.Add(flowLayoutPanel4);
            var hints=TermHelp21.Setting();
            hints.Dock=DockStyle.Top;
            hints.Padding=new Padding(8,5,0,5);
            f.Controls.Add(hints);
            if(!match)
            {
                var tools=TesterView21.Setting(ChangeMode21);
                tools.Dock=DockStyle.Top;
                tools.Padding=new Padding(8,5,0,5);
                var info=new Label{
                    Dock=DockStyle.Top,Height=32,Padding=new Padding(10,0,0,0),ForeColor=Color.DimGray};
                void explain()=>info.Text=tools.Checked?"Матч-центр и источники включены · "+Snapshots11.Version:
                    "Показывает источники, прогнозы и матчи без записи в карьеру.";
                tools.CheckedChanged+=(s,e)=>explain();
                explain();
                f.Controls.Add(info);
                f.Controls.Add(tools);
            }
            Func<int, int> order = delegate(int i)
			{
				ToolPosition toolPosition = Setting(key, i);
				return (toolPosition != null) ? toolPosition.Order : i;
			};
			int[] slots = null;
			Action<int> refresh = delegate(int keep)
			{
				slots = Enumerable.Range(0, buttons.Length).OrderBy(order).ToArray();
				list.Items.Clear();
				int[] array = slots;
				foreach (int num in array)
				{
					ToolPosition toolPosition = Setting(key, num);
					list.Items.Add(((toolPosition != null && toolPosition.Hidden) ? "Скрыта · " : "") + ((!string.IsNullOrEmpty(buttons[num].AccessibleName)) ? buttons[num].AccessibleName : buttons[num].Text));
				}
				if (slots.Length > 0)
				{
					list.SelectedIndex = Math.Max(0, Array.IndexOf(slots, keep));
				}
			};
			Func<int, ToolPosition> edit = delegate(int i)
			{
				ToolPosition toolPosition = Setting(key, i);
				if (toolPosition == null)
				{
					toolPosition = new ToolPosition
					{
						Page = key,
						Slot = i,
						Order = i
					};
					game.PageTools.Add(toolPosition);
				}
				return toolPosition;
			};
			bool layoutEdited=false;
			Action<string, FlowLayoutPanel, Action> action = delegate(string caption, FlowLayoutPanel bar, Action act)
			{
				Button button = new Button
				{
					Text = caption,
					AutoSize = true
				};
				bar.Controls.Add(button);
				button.Click += delegate
				{
					if(caption!="Готово")layoutEdited=true;
					act();
				};
			};
			Action<int, int> move = delegate(int dx, int dy)
			{
				if (list.SelectedIndex >= 0)
				{
					int num = slots[list.SelectedIndex];
					ToolPosition toolPosition = edit(num);
					if (match)
					{
						int num2 = list.SelectedIndex + dx + dy;
						if (num2 < 0 || num2 >= slots.Length)
						{
							return;
						}
						int order2 = toolPosition.Order;
						ToolPosition toolPosition2 = edit(slots[num2]);
						toolPosition.Order = toolPosition2.Order;
						toolPosition2.Order = order2;
					}
					else
					{
						Button b = buttons[num];
						Rectangle value;
						if (!designBounds.TryGetValue(b, out value))
						{
							return;
						}
						Rectangle proposed = value;
						proposed.Offset(Math.Max(-value.X, Math.Min(992 - value.Right, toolPosition.X + dx * 16)), Math.Max(-value.Y, Math.Min(540 - value.Bottom, toolPosition.Y + dy * 12)));
						if (designBounds.Any((KeyValuePair<Control, Rectangle> pair) => pair.Key.Parent == b.Parent && pair.Key != b && UserBounds(pair.Key, pair.Value).IntersectsWith(proposed)))
						{
							f.Text = "Настройки страницы";
							list.Items[list.SelectedIndex] = b.Text + "   •   место занято";
							return;
						}
						toolPosition.X = proposed.X - value.X;
						toolPosition.Y = proposed.Y - value.Y;
					}
					apply();
					refresh(num);
				}
			};
			if (!match && PageTables41(key).Any())
			{
				flowLayoutPanel4.Visible = true;
				flowLayoutPanel4.AutoSize = true;
				flowLayoutPanel4.Height = 40;
				action("Сбросить ширину столбцов", flowLayoutPanel4, () => ResetTables41(key));
			}
			action("←", flowLayoutPanel2, delegate
			{
				move(-1, 0);
			});
			action("→", flowLayoutPanel2, delegate
			{
				move(1, 0);
			});
			if (!match)
			{
				action("↑", flowLayoutPanel2, delegate
				{
					move(0, -1);
				});
				action("↓", flowLayoutPanel2, delegate
				{
					move(0, 1);
				});
			}
			action("Скрыть / показать", flowLayoutPanel2, delegate
			{
				if (list.SelectedIndex >= 0)
				{
					int num = slots[list.SelectedIndex];
					ToolPosition toolPosition = edit(num);
					toolPosition.Hidden = !toolPosition.Hidden;
					apply();
					refresh(num);
				}
			});
			if (match)
			{
				action("Карточки ↑", flowLayoutPanel4, delegate
				{
					game.CardsPercent = Math.Min(80, game.CardsPercent + 5);
					apply();
				});
				action("Карточки ↓", flowLayoutPanel4, delegate
				{
					game.CardsPercent = Math.Max(20, game.CardsPercent - 5);
					apply();
				});
				action("Лёд шире →", flowLayoutPanel4, delegate
				{
					game.IceWidthPercent = Math.Min(85, game.IceWidthPercent + 5);
					apply();
				});
				action("Лёд уже ←", flowLayoutPanel4, delegate
				{
					game.IceWidthPercent = Math.Max(25, game.IceWidthPercent - 5);
					apply();
				});
				action("Поменять блоки местами", flowLayoutPanel4, delegate
				{
					game.BoardFirst = !game.BoardFirst;
					apply();
				});
				action("Скрыть / показать карточки", flowLayoutPanel4, delegate
				{
					game.HideIceCards = !game.HideIceCards;
					if (game.HideIceCards)
					{
						game.HideTacticalBoard = false;
					}
					apply();
				});
				action("Скрыть / показать доску", flowLayoutPanel4, delegate
				{
					game.HideTacticalBoard = !game.HideTacticalBoard;
					if (game.HideTacticalBoard)
					{
						game.HideIceCards = false;
					}
					apply();
				});
			}
			action("Сбросить", flowLayoutPanel2, delegate
			{
				game.PageTools.RemoveAll((ToolPosition x) => x.Page == key);
				if (match)
				{
					game.CardsPercent = 48;
					game.IceWidthPercent = 60;
					game.BoardFirst = (game.HideIceCards = (game.HideTacticalBoard = false));
				}
				apply();
				refresh(0);
			});
			action("Готово", flowLayoutPanel2, delegate
			{
				f.Close();
			});
			refresh(0);
			f.FormClosed += delegate
			{
				if (layoutEdited && !Running14 && !closingDesks && !base.IsDisposed && (!match || key == "test"))
				{
					Change(() => "");
				}
			};
            if(match)Desk14.Lifetime(owner,f);
            ShowDesk(f);
		}

		private void MatchPageSettings(Form f, FlowLayoutPanel actions, MatchIceView ice, SplitContainer split, string key, Timer timer, Action paint)
		{
			Control[] originals = actions.Controls.Cast<Control>().ToArray();
			Font gameFont = null;
			EventHandler scale = delegate
			{
				Font font = gameFont;
				gameFont = new Font("Segoe UI", 10f * (new float[4] { 0.85f, 1f, 1.25f, 1.5f })[Math.Max(0, zoom.SelectedIndex)]);
				ice.Font = gameFont;
				ice.AutoScrollPosition = Point.Empty;
				ice.Arrange();
				if (font != null)
				{
					font.Dispose();
				}
			};
			zoom.SelectedIndexChanged += scale;
			scale(null, EventArgs.Empty);
			f.Disposed += delegate
			{
				zoom.SelectedIndexChanged -= scale;
				if (gameFont != null)
				{
					gameFont.Dispose();
				}
			};
			Button[] buttons = (from b in originals.OfType<Button>()
				where b.Visible || (b.Text != "Сыграть ещё раз" && b.Text != "До конца матча") || key == "test"
				select b).ToArray();
			Action apply = delegate
			{
				var array = (from x in buttons.Select((Button b, int i) => new
					{
						Button = b,
						Pos = Setting(key, i),
						Index = i
					})
					orderby (x.Pos != null) ? x.Pos.Order : x.Index
					select x).ToArray();
				Control[] array2 = originals.ToArray();
				int num = 0;
				for (int num2 = 0; num2 < array2.Length; num2++)
				{
					if (buttons.Contains(array2[num2]))
					{
						array2[num2] = array[num++].Button;
					}
				}
				for (int num3 = 0; num3 < array2.Length; num3++)
				{
					actions.Controls.SetChildIndex(array2[num3], num3);
				}
				var array3 = array;
				foreach (var anon in array3)
				{
					anon.Button.Visible = anon.Pos == null || !anon.Pos.Hidden;
				}
				if (split.ClientSize.Width > 120)
				{
					int width = split.ClientSize.Width;
					int num5 = Math.Min(330, width / 2);
					int val = Math.Min(175, width / 4);
					split.SplitterDistance = Math.Max(val, Math.Min(width - num5 - split.SplitterWidth, width * (100 - Math.Max(25, Math.Min(85, game.IceWidthPercent))) / 100));
				}
				ice.AutoScrollPosition = Point.Empty;
				ice.Arrange();
			};
			Button button = new Button();
			button.Text = "Настройки страницы";
			button.AutoSize = true;
			Button button2 = button;
			actions.Controls.Add(button2);
			Action open = delegate
			{
				timer.Stop();
				paint();
				ConfigurePage(f, key, buttons, apply, true);
			};
			button2.Click += delegate
			{
				open();
			};
			f.KeyPreview = true;
			f.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Escape)
				{
					e.SuppressKeyPress = true;
					open();
				}
			};
			split.SplitterMoving += delegate(object s, SplitterCancelEventArgs e)
			{
				if (split.Width > 400)
				{
					e.SplitX = Math.Max(Math.Min(175, split.Width / 4), Math.Min(e.SplitX, split.Width - Math.Min(330, split.Width / 2) - split.SplitterWidth));
				}
			};
			split.SplitterMoved += delegate
			{
				if (split.Capture && split.Width > 0)
				{
					game.IceWidthPercent = Math.Max(25, Math.Min(85, 100 - 100 * split.SplitterDistance / split.Width));
				}
			};
			f.Shown += delegate
			{
				apply();
			};
			f.ResizeEnd += delegate
			{
				apply();
			};
			f.SizeChanged += delegate
			{
				if (f.Visible && f.WindowState != FormWindowState.Minimized)
				{
					ice.Arrange();
				}
			};
		}

		private void ChooseTraining(Player p, int index)
		{
			if (p.Team == game.Club && p.TrainingFocus != index)
			{
                if(p.Profile31==null || index< -1 || index>=6)return;
                string key=Skills31.Main(p.Profile31.Goalie,index);
                Training231(p,NewOrder231("focus",p).Focus344(key));
			}
		}

		private void OpenPlayerHistory(Player p)
		{
			if (p == null) return;
			var form2=new SeasonDesk51(p.Name,p.Position,Font);
			form2.Present(Projection.Seasons51(game,p));
			var timeline=new Button{Text="Карьера, награды и переходы",Dock=DockStyle.Bottom,Height=34};
			timeline.Click+=(s,e)=>HistoryWindow5(2,id:p.Id);
			form2.Controls.Add(timeline);
			if(CoachLink9(p) is Button mentorLink)form2.Controls.Add(mentorLink);
			if (p.Team == game.Club)
			{
				ComboBox focus = new ComboBox
				{
					Dock = DockStyle.Bottom,
					DropDownStyle = ComboBoxStyle.DropDownList
				};
				focus.Items.Add("Индивидуальная тренировка · выбор штаба");
				string[] array5 = (p.Position == "Вратарь" ? Hockey.GoalieSkills : Hockey.Skills);
				foreach (string text2 in array5)
				{
					focus.Items.Add("Индивидуальная тренировка · " + text2);
				}
				focus.SelectedIndex = p.TrainingFocus + 1;
				focus.SelectedIndexChanged += delegate
				{
					ChooseTraining(p, focus.SelectedIndex - 1);
				};
				form2.Controls.Add(focus);
				ShowDesk(form2, delegate
				{
					form2.Present(Projection.Seasons51(game,p));
					focus.Enabled = p.Team == game.Club;
					focus.SelectedIndex = p.TrainingFocus + 1;
				});
			}
			else
			{
				ShowDesk(form2,()=>form2.Present(Projection.Seasons51(game,p)));
			}
		}

		private async void OpenMatch(bool test = false)
		{
			if(test && !TesterView21.Enabled)return;
            if(!test && Running14){Writable14();return;}
			if (!test && game.PendingFixtures)
			{
				ManualDay(this);
				return;
			}
			if(!test && (Nhl82.Is(game.Club)||Nhl82.Is(homeClub.SelectedIndex)||Nhl82.Is(awayClub.SelectedIndex))){Desk14.Note(this,"Четыре предсезонных матча НХЛ назначены автоматически. Откройте календарь клуба.");return;}
			PeriodGame existing = (test ? null : game.MatchesOn(game.Day).FirstOrDefault(g => (g.Stage == 0 && !Nhl82.Is(g.Home) || (g.Home == homeClub.SelectedIndex && g.Visitors == awayClub.SelectedIndex))));
			if (!test && existing == null && game.MatchDays.Contains(game.Day) && !game.MatchesOn(game.Day).Any())
			{
				Desk14.Note(this, "За сегодня уже заполнен ручной протокол. Для нового контрольного матча перейдите на следующий день.");
				return;
			}
			int home = ((homeClub.SelectedIndex < 0) ? game.Club : homeClub.SelectedIndex);
			if (!test && existing == null && game.MatchesOn(game.Day).Any(g => (g.Home == home || g.Visitors == home || g.Home == awayClub.SelectedIndex || g.Visitors == awayClub.SelectedIndex)))
			{
				Desk14.Note(this, "Один из клубов сегодня уже играл. Выберите другой клуб или следующий игровой день.");
				return;
			}
			if (existing == null && !game.CanPlay(home, awayClub.SelectedIndex))
			{
				Desk14.Note(this, "Для матча у каждого клуба должны быть здоровые вратарь и два полевых.");
				return;
			}
			Player[] goalies = new Player[2];
			int i;
			for (i = 0; i < 2; i++)
			{
				goalies[i] = game.Players.FirstOrDefault((Player p) => p.Team == ((i == 0) ? home : awayClub.SelectedIndex) && p.Name == trialGoalie[i].Text);
			}
			Func<PeriodGame> fresh = () => game.CreateMatch(home, awayClub.SelectedIndex, trialStyle.Select((ComboBox c, int num) => (c.SelectedIndex >= 0) ? c.SelectedIndex : game.SystemFor((num == 0) ? home : awayClub.SelectedIndex)).ToArray(), goalies, homeAdvantage.Checked, Guid.NewGuid().GetHashCode());
			PeriodGame match = existing ?? fresh();
			Form dialog = new Form
			{
				Name=test?"Tester21":"CareerMatch21",
                Text = (test ? "Тестовый матч · без записи в карьеру · " : ((match.Stage == 0) ? "Контрольный матч · " : "Официальный матч · ")) + game.DateOf(game.Day),
				ClientSize = MatchWindowSize(),
				MinimumSize = new Size(760, 490),
				StartPosition = FormStartPosition.CenterParent,
				Font = Font
			};
			Timer timer = new Timer
			{
				Interval = 200
			};
			var pace = new IceClock(timer);
			dialog.FormClosed += delegate
			{
				timer.Dispose();
			};
			Label top = new Label
			{
				Dock = DockStyle.Top,
				AutoEllipsis = true,
				Height = Font.Height*5+10,
                BackColor=ClubUi.Ink, ForeColor=Color.White,
                TextAlign=ContentAlignment.MiddleLeft,
				Padding = new Padding(10,4,0,4)
			};
			MatchReportBox events = new MatchReportBox();
			SplitContainer split = new SplitContainer
			{
				Dock = DockStyle.Fill,
				Size = new Size(1000, 360),
				SplitterDistance = 400
			};
			MatchIceView rink = new MatchIceView(game)
			{
				Dock = DockStyle.Fill
			};
			split.Panel1.Controls.Add(events);
			split.Panel2.Controls.Add(rink);
			FlowLayoutPanel bar = new FlowLayoutPanel
			{
				Dock = DockStyle.Bottom,
				Height = Math.Max(80,Font.Height*3+20),
                BackColor=ClubUi.Paper,
				AutoScroll = true,
				Padding = new Padding(4)
			};
			Button next = new Button
			{
				AutoSize = true
			};
			Button finish = new Button
			{
				AutoSize = true,
				Text = "До перерыва"
			};
			ComboBox speed = Choice(MatchSpeeds);
			speed.Width = 78;
			speed.SelectedIndex = 2;
			ComboBox archive = new ComboBox
			{
				Width = 260,
				DropDownStyle = ComboBoxStyle.DropDownList
			};
			List<PeriodGame> archiveGames = new PeriodGame[1] { match }.Concat(from g in game.Games
				where !test && g != match && !g.SummaryOnly
				orderby g.Day descending
				select g).ToList();
			foreach (PeriodGame item in archiveGames)
			{
				archive.Items.Add(game.DateOf(item.Day) + " · " + Hockey.Clubs[item.Home] + " — " + Hockey.Clubs[item.Visitors]);
			}
			archive.SelectedIndex = 0;
			ComboBox view = Choice(new string[6] { "События", "Смены хозяев", "Смены гостей", "Броски по зонам", "Голы и моменты", "Действия игроков" });
			view.Width = 192;
			view.DropDownWidth = 230;
			Button repeat = new Button
			{
				Text = "Сыграть ещё раз",
				AutoSize = true,
				Visible = test
			};
			Button toEnd = new Button
			{
				Text = "До конца матча",
				AutoSize = true,
				Visible = test
			};
			bar.Controls.AddRange(new Control[7] { next, finish, speed, archive, view, toEnd, repeat });
			Action render = delegate
			{
				PeriodGame periodGame = archiveGames[archive.SelectedIndex];
				top.Text = string.Format("{0}    {1}:{2}    {3}     ·     {4}    {5}\r\nБроски {6}:{7}    ·    удаления {8}:{9}    ·    голы в большинстве {10}:{11}    ·    в меньшинстве {12}:{13}\r\n", Hockey.Clubs[periodGame.Home], periodGame.Score[0], periodGame.Score[1], Hockey.Clubs[periodGame.Visitors], MatchPlayer.Clock(periodGame.OfficialMs321/1000), (periodGame.Period == 3) ? periodGame.Outcome() : ((periodGame.ClockSeconds % 1200 == 0 && !timer.Enabled) ? (periodGame.Period==0?"До начала матча":"Перерыв") : (periodGame.PlayingOvertime ? (periodGame.Shootout?"Серия буллитов":"Овертайм") : ("Период " + (periodGame.Period + 1)))), periodGame.Squad.Where((MatchPlayer p) => p.Side == 0).Sum((MatchPlayer p) => p.Shots), periodGame.Squad.Where((MatchPlayer p) => p.Side == 1).Sum((MatchPlayer p) => p.Shots), periodGame.Penalties[0], periodGame.Penalties[1], periodGame.PowerGoals[0], periodGame.PowerGoals[1], periodGame.ShortGoals[0], periodGame.ShortGoals[1]) + periodGame.LiveNumbers();
				int ms = MatchIntervals[speed.SelectedIndex];
				pace.Sync(periodGame.Shootout ? Math.Max(950, ms * 3) : ms);
				rink.ShowShift(periodGame, timer.Enabled ? pace : null);
				string value = ((view.SelectedIndex == 5) ? string.Join("\r\n", periodGame.ActionSummary()) : ((view.SelectedIndex == 4) ? string.Join("\r\n", periodGame.Moments()) : ((view.SelectedIndex == 3) ? string.Join("\r\n", periodGame.ShotDetails()) : ((view.SelectedIndex > 0) ? BenchReport.Text(periodGame, view.SelectedIndex - 1) : ((periodGame.Events.Count == 0) ? ("Стартовые вратари: " + string.Join(" и ", from p in periodGame.Squad
					where p.Goalie && p.Played
					select p.Name) + "\r\nВыберите скорость и запустите первый период.") : string.Join("\r\n", periodGame.Events))))));
				events.Display(value, view.SelectedIndex == 0 && periodGame.Period < 3);
				next.Text = (timer.Enabled ? "Пауза" : ((periodGame.Period == 3) ? "Матч завершён" : (periodGame.PlayingOvertime ? (periodGame.Shootout?"Продолжить серию":"Продолжить овертайм") : ((periodGame.ClockSeconds % 1200 == 0) ? ("Сыграть период " + (periodGame.Period + 1)) : "Продолжить период"))));
				Button button = next;
				bool enabled = (finish.Enabled = periodGame == match && periodGame.Period < 3);
				button.Enabled = enabled;
                toEnd.Enabled=enabled;
				speed.Enabled = next.Enabled && periodGame.LiveModel;
			};
			bar.Controls.Add(RinkButton(dialog, delegate
			{
				timer.Stop();
				render();
				return archiveGames[archive.SelectedIndex];
			}));
			bool dirty = false;
			Action save = delegate
			{
				if (!dirty)
				{
					return;
				}
				try
				{
					Saves.Write(game, activeSave);
					dirty = false;
				}
				catch (Exception ex)
				{
					timer.Stop();
					Desk14.Note(dialog, "Не удалось сохранить матч: " + ex.Message);
				}
			};
			Broadcast broadcast = null;
			Action<int> tick = delegate(int seconds)
			{
				if (seconds == 5)
				{
					broadcast.Before(match);
				}
				int period = match.Period;
				int clockSeconds = match.ClockSeconds;
				if (!(test ? match.Step(seconds, timer.Enabled) : game.PlaySlice(match, seconds, timer.Enabled)))
				{
					timer.Stop();
					render();
				}
				else
				{
					dirty = !test;
					if (period != match.Period)
					{
						timer.Stop();
					}
					if (seconds == 5)
					{
						broadcast.After(match);
					}
					if (clockSeconds / 60 != match.ClockSeconds / 60 || clockSeconds == 0 || match.Shootout || !timer.Enabled)
					{
						save();
					}
					render();
				}
			};
			timer.Tick += delegate
			{
				pace.Pulse(() => tick(5));
			};
			speed.SelectedIndexChanged += delegate
			{
				render();
			};
			view.SelectedIndexChanged += delegate
			{
				render();
			};
			archive.SelectedIndexChanged += delegate
			{
				timer.Stop();
				save();
				render();
			};
			next.Click += delegate
			{
				if (timer.Enabled)
				{
					timer.Stop();
					save();
					render();
				}
				else if (!match.LiveModel)
				{
					tick(1200);
				}
				else
				{
					timer.Start();
					tick(5);
				}
			};
			finish.Click += delegate
			{
				timer.Stop();
				tick(1200);
			};
			toEnd.Click += delegate
			{
				timer.Stop();
				while (match.Period < 3)
				{
					match.NextPeriod();
				}
				archive.SelectedIndex = archiveGames.IndexOf(match);
				render();
			};
			repeat.Click += delegate
			{
				timer.Stop();
				match = fresh();
				archiveGames.Add(match);
				archive.Items.Add("Тест " + archiveGames.Count + " · " + Hockey.Clubs[match.Home] + " — " + Hockey.Clubs[match.Visitors]);
				archive.SelectedIndex = archiveGames.Count - 1;
				render();
			};
			dialog.FormClosing += delegate(object s, FormClosingEventArgs e)
			{
				timer.Stop();
				save();
				if (dirty)
				{
					e.Cancel = true;
				}
			};
			dialog.Controls.Add(split);
			dialog.Controls.Add(top);
			dialog.Controls.Add(bar);
			broadcast = new Broadcast(dialog, game, () => archiveGames[archive.SelectedIndex], timer, speed, bar, render);
			render();
			MatchPageSettings(dialog, bar, rink, split, test ? "test" : "career-match", timer, render);
			if (test)
			{
				ShowDesk(dialog);
				return;
			}
			try{await RunBusyDesk(dialog);Sync14(Selected?.Id);}
            finally{FinishBusyDesk();}
		}

		private void OpenProgress(bool body = false)
		{
			string text = (body ? "Физическая форма" : "Динамика сезона");
			if (FocusDesk(text))
			{
				return;
			}
			Form f = new Form
			{
				Text = text,
				Font = Font,
				ClientSize = new Size(1000, 626),
				MinimumSize = new Size(735, 480),
				BackColor = Color.White
			};
			TableLayoutPanel top = new TableLayoutPanel
			{
				Dock = DockStyle.Top,
				Height = 78,
				ColumnCount = 3,
				RowCount = 1,
				BackColor = ink
			};
			Label[] summary = new Label[3];
			for (int i = 0; i < 3; i++)
			{
				top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333332f));
				summary[i] = new Label
				{
					Dock = DockStyle.Fill,
					ForeColor = Color.White,
					TextAlign = ContentAlignment.MiddleLeft,
					Padding = new Padding(8, 0, 2, 0),
					AutoEllipsis = true
				};
				top.Controls.Add(summary[i], i, 0);
			}
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Top;
			flowLayoutPanel.AutoSize = true;
			flowLayoutPanel.WrapContents = true;
			flowLayoutPanel.Padding = new Padding(7, 5, 0, 4);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			ComboBox role = Choice(new string[4] { "Все амплуа", "Нападающий", "Защитник", "Вратарь" });
			role.Width = 170;
			CheckBox only = new CheckBox
			{
				AutoSize = true,
				Text = "Только изменения",
				Margin = new Padding(10, 6, 8, 0)
			};
			Button card = new Button
			{
				Text = "Карточка игрока",
				AutoSize = true,
				FlatStyle = FlatStyle.Flat,
				BackColor = blue,
				ForeColor = Color.White
			};
			flowLayoutPanel2.Controls.AddRange(new Control[4]
			{
				role,
				only,
				card,
				new Label
				{
					Text = (body ? "Изменения за сезон, кг" : "Δ по оценкам штаба   ·   Цены в млн ₽"),
					AutoSize = true,
					Margin = new Padding(10, 8, 0, 0)
				}
			});
			ComboBox training = null;
			if (body)
			{
				training = new ComboBox
				{
					Width = 240,
					DropDownStyle = ComboBoxStyle.DropDownList
				};
				flowLayoutPanel2.Controls.Add(training);
				flowLayoutPanel2.Controls.SetChildIndex(training, 3);
			}
			DataGridView grid = new DataGridView
			{
				Dock = DockStyle.Fill,
				ReadOnly = true,
				MultiSelect = false,
				SelectionMode = DataGridViewSelectionMode.FullRowSelect,
				BackgroundColor = Color.White,
				AllowUserToResizeRows = false,
				AllowUserToAddRows = false,
				AllowUserToDeleteRows = false,
				RowHeadersVisible = false,
				AutoGenerateColumns = false,
				BorderStyle = BorderStyle.None,
				CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
				GridColor = Color.FromArgb(224, 232, 238),
				ColumnHeadersHeight = 46,
				EnableHeadersVisualStyles = false
			};
			grid.RowTemplate.Height = 27;
			grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 237, 245);
			grid.ColumnHeadersDefaultCellStyle.ForeColor = ink;
			grid.DefaultCellStyle.ForeColor = ink;
			grid.DefaultCellStyle.SelectionBackColor = blue;
			grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(244, 248, 251);
			string[] array = new string[9] { "Хоккеист", "Было", "Сейчас", "Δ оц.", "Цена была", "Цена сейчас", "Δ цена", "Δ оценок", "Сдвиг оценки" };
			int[] array2 = new int[9] { 184, 66, 74, 60, 78, 87, 74, 86, 190 };
			if (body)
			{
				array = new string[9] { "Хоккеист", "Рост, см", "Было, кг", "Вес, кг", "Δ вес", "Δ мышцы", "Δ жир", "Усталость", "Форма" };
				array2 = new int[9] { 186, 78, 82, 82, 74, 95, 78, 100, 180 };
			}
			for (int j = 0; j < array.Length; j++)
			{
				DataGridViewTextBoxColumn dataGridViewTextBoxColumn = new DataGridViewTextBoxColumn();
				dataGridViewTextBoxColumn.HeaderText = array[j];
				dataGridViewTextBoxColumn.Name = "col" + j;
				dataGridViewTextBoxColumn.Width = array2[j];
				dataGridViewTextBoxColumn.SortMode = DataGridViewColumnSortMode.Automatic;
				dataGridViewTextBoxColumn.ValueType = ((j == 0 || j == 8 || !body && (j == 1 || j == 2)) ? typeof(string) : ((body && j >= 2 && j <= 6) ? typeof(double) : typeof(int)));
				DataGridViewTextBoxColumn dataGridViewTextBoxColumn2 = dataGridViewTextBoxColumn;
				if (j != 0 && j != 8)
				{
					dataGridViewTextBoxColumn2.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
				}
				if (body && j >= 2 && j <= 6)
				{
					dataGridViewTextBoxColumn2.DefaultCellStyle.Format = ((j < 4) ? "0.0" : "+0.0;−0.0;0.0");
				}
				if (!body && (j == 3 || j == 6 || j == 7))
				{
					dataGridViewTextBoxColumn2.DefaultCellStyle.Format = "+0;−0;0";
				}
				dataGridViewTextBoxColumn2.DefaultCellStyle.NullValue = "—";
				grid.Columns.Add(dataGridViewTextBoxColumn2);
			}
			grid.Columns[0].Frozen = true;
			grid.Columns[8].MinimumWidth = 180;
			grid.Columns[8].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
			TextBox detail = new TextBox
			{
				Dock = DockStyle.Bottom,
				Height = (body ? 148 : 145),
				BackColor = Color.FromArgb(239, 246, 250),
				ForeColor = ink,
				BorderStyle = BorderStyle.FixedSingle,
				ReadOnly = true,
				Multiline = true,
				ScrollBars = ScrollBars.Vertical,
				TabStop = false
			};
			Label hint = flowLayoutPanel2.Controls.OfType<Label>().Last();
			Action compact = delegate
			{
				hint.Visible = f.ClientSize.Width >= (body ? 932 : 880);
				bool flag = f.ClientSize.Height < 535;
				top.Height = (flag ? 58 : 78);
				detail.Height = (flag ? 112 : (body ? 148 : 145));
			};
			f.ClientSizeChanged += delegate
			{
				compact();
			};
			compact();
			Func<ProgressRow> selected = () => (grid.CurrentRow != null) ? (grid.CurrentRow.Tag as ProgressRow) : null;
			bool syncingFocus = false;
			Action describe = delegate
			{
				ProgressRow progressRow = selected();
				card.Enabled = progressRow != null;
				if (body)
				{
					syncingFocus = true;
					try
					{
						training.Enabled = progressRow != null;
						training.Items.Clear();
						if (progressRow != null)
						{
							training.Items.Add("Тренировки · выбор штаба");
							string[] labels = progressRow.Labels;
							foreach (string text2 in labels)
							{
								training.Items.Add("Тренировки · " + text2);
							}
							training.SelectedIndex = progressRow.P.TrainingFocus + 1;
						}
					}
					finally
					{
						syncingFocus = false;
					}
				}
				detail.Text = ((progressRow == null) ? "Нет игроков по выбранным условиям." : (body ? (progressRow.P.Name + "  ·  " + progressRow.P.Position + "  ·  " + ((TesterView21.Enabled && progressRow.Start.Day==progressRow.Start.BodyDay)?progressRow.Start.Source:"Изменения с") + " " + game.DateOf(progressRow.Start.BodyDay) + "\r\n" + Projection.BodyNote9(progressRow.P) + "\r\nАкцент тренировок  ·  " + ((progressRow.P.TrainingFocus < 0) ? "Выбор штаба" : progressRow.Labels[progressRow.P.TrainingFocus]) + "    ·    Выберите акцент в списке над таблицей") : progressRow.Detail(game)));
				detail.Select(0, 0);
			};
			if (body)
			{
				training.SelectedIndexChanged += delegate
				{
					ProgressRow progressRow = selected();
					if (!syncingFocus && progressRow != null && training.SelectedIndex >= 0 && progressRow.P.TrainingFocus != training.SelectedIndex - 1)
					{
						ChooseTraining(progressRow.P, training.SelectedIndex - 1);
					}
				};
			}
			bool updating = false;
			Action show = delegate
			{
				ProgressRow previous = selected();
				int index = ((grid.SortedColumn == null) ? 3 : grid.SortedColumn.Index);
				bool flag = grid.SortOrder == SortOrder.Ascending;
				ProgressRow[] source = (from r in game.ClubProgress()
					where role.SelectedIndex == 0 || r.P.Position == role.Text
					select r).ToArray();
				ProgressRow[] visible = source.Where((ProgressRow r) => !only.Checked || r.BodyChanged || (!body && (r.RatingDelta != 0 || r.MarketDelta != 0 || r.FeeDelta.GetValueOrDefault() != 0 || r.Start.Wage != r.P.Wage || Enumerable.Range(0,6).Any(i=>r.Change(i)!=0)))).ToArray();
				Action<int, string, Func<ProgressRow, int>, string> action = delegate(int num3, string label, Func<ProgressRow, int> metric, string unit)
				{
					ProgressRow progressRow = visible.OrderByDescending(metric).ThenBy((ProgressRow r) => r.P.Name).FirstOrDefault();
					summary[num3].Text = label + "\r\n" + ((progressRow == null || metric(progressRow) <= 0) ? "Пока без роста" : (progressRow.P.Name + "  " + ProgressRow.Signed(metric(progressRow)) + unit));
				};
				if (body)
				{
					summary[0].Text = "СРЕДНИЙ РОСТ  /  ВЕС\r\n" + ((visible.Length == 0) ? "—" : (visible.Average((ProgressRow r) => r.P.HeightCm).ToString("F1") + " см  ·  " + visible.Average((ProgressRow r) => r.P.WeightKg).ToString("F1") + " кг"));
					summary[1].Text = "НАБРАЛИ МЫШЦЫ\r\n" + visible.Count((ProgressRow r) => r.MuscleDelta > 0.0) + " из " + visible.Length;
					summary[2].Text = "ДОЛГИЙ ПРОСТОЙ\r\n" + visible.Count((ProgressRow r) => r.P.LowLoadDays > 9) + " из " + visible.Length;
				}
				else
				{
					action(0, "ОЦЕНКА ШТАБА", (ProgressRow r) => r.RatingDelta, "");
					action(1, "ЦЕНА ПЕРЕХОДА", (ProgressRow r) => r.FeeDelta.GetValueOrDefault(), " млн ₽");
					action(2, "СУММА ОЦЕНОК", (ProgressRow r) => r.Gain, "");
				}
				updating = true;
				grid.SuspendLayout();
				try
				{
					grid.Rows.Clear();
					foreach (ProgressRow item in visible.OrderBy((ProgressRow r) => r.P.Name))
					{
						int index2 = (body ? grid.Rows.Add(item.P.Name, item.P.HeightCm, Math.Round(item.Start.WeightKg, 1), Math.Round(item.P.WeightKg, 1), item.WeightDelta, item.MuscleDelta, item.FatDelta, (int)Math.Round(item.P.Fatigue), Career.FormNames[item.P.FormTier()]) : grid.Rows.Add(item.P.Name, item.StartBand9, item.CurrentBand9, item.RatingDelta, (item.Start.Team < 0) ? ((int?)null) : new int?(item.Start.Fee), item.Fee, item.FeeDelta, item.Gain, item.KeyChange));
						DataGridViewRow dataGridViewRow = grid.Rows[index2];
						dataGridViewRow.Tag = item;
						dataGridViewRow.Cells[0].ToolTipText = (TesterView21.Enabled?item.Start.Source+" · ":"")+game.DateOf(item.Start.Day) + " · двойной щелчок открывает карточку";
						if (body)
						{
							if (item.MuscleDelta != 0.0)
							{
								dataGridViewRow.Cells[5].Style.ForeColor = ((item.MuscleDelta > 0.0) ? Color.SeaGreen : Color.Firebrick);
							}
							if (item.FatDelta != 0.0)
							{
								dataGridViewRow.Cells[6].Style.ForeColor = ((item.FatDelta < 0.0) ? Color.SeaGreen : Color.Firebrick);
							}
						}
						else
						{
							int[] array3 = new int[3] { 3, 6, 7 };
							foreach (int index3 in array3)
							{
								int num2 = Convert.ToInt32(dataGridViewRow.Cells[index3].Value);
								if (num2 != 0)
								{
									dataGridViewRow.Cells[index3].Style.ForeColor = ((num2 > 0) ? Color.SeaGreen : Color.Firebrick);
								}
							}
						}
					}
					grid.Sort(grid.Columns[index], (!flag) ? ListSortDirection.Descending : ListSortDirection.Ascending);
					if (grid.Rows.Count > 0)
					{
						DataGridViewRow dataGridViewRow2 = ((previous == null) ? null : grid.Rows.Cast<DataGridViewRow>().FirstOrDefault((DataGridViewRow row) => ((ProgressRow)row.Tag).P == previous.P));
						grid.CurrentCell = (dataGridViewRow2 ?? grid.Rows[0]).Cells[0];
					}
				}
				finally
				{
					grid.ResumeLayout();
					updating = false;
				}
				describe();
			};
			grid.CurrentCellChanged += delegate
			{
				if (!updating)
				{
					describe();
				}
			};
			grid.Sorted += delegate
			{
				if (!updating)
				{
					describe();
				}
			};
			role.SelectedIndexChanged += delegate
			{
				show();
			};
			only.CheckedChanged += delegate
			{
				show();
			};
			card.Click += delegate
			{
				ProgressRow progressRow = selected();
				if (progressRow != null)
				{
					OpenProfile(progressRow.P, f);
				}
			};
			grid.CellDoubleClick += delegate(object s, DataGridViewCellEventArgs e)
			{
				if (e.RowIndex >= 0)
				{
					card.PerformClick();
				}
			};
			f.Controls.Add(grid);
			f.Controls.Add(detail);
			f.Controls.Add(flowLayoutPanel2);
			f.Controls.Add(top);
			show();
			ShowDesk(f, show);
		}

		private void OpenRink(IWin32Window owner, PeriodGame m)
		{
			if (m != null && m.SummaryOnly)
			{
				ShowMatchSummary(m);
				return;
			}
			if (m == null || m.FrameCount == 0)
			{
				Desk14.Note(owner, "Для повтора нужны записанные координаты. В новом матче сыграйте хотя бы пять секунд.");
				return;
			}
			var form2 = new MotionReplay(m, MatchSpeeds, MatchIntervals);
            ShowDesk(form2,()=>{if(CurrentSummary(m)!=null)form2.Close();});
		}

		private Button RinkButton(Form owner, Func<PeriodGame> match)
		{
			Button button = new Button();
			button.Text = "Площадка · повтор";
			button.AutoSize = true;
			Button button2 = button;
			button2.Click += delegate
			{
				OpenRink(owner, match());
			};
			return button2;
		}

		private void ShowMatchResult(PeriodGame m)
		{
			if (m == null) return;
			var available = CurrentSummary(m);
			if (available != null)
			{
				ShowMatchSummary(available);
				return;
			}
			Form form = new Form
			{
				Text = game.DateOf(m.Day) + " · " + Hockey.Clubs[m.Home] + " — " + Hockey.Clubs[m.Visitors],
				Size = new Size(780, 570),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			List<string> list = new List<string> { Career.StageName(m.Stage) + " · " + m.Score[0] + ":" + m.Score[1] + " · " + m.Outcome() };
			if (!m.Forfeit)
			{
				list.Add("Голы и опасные моменты");
				list.AddRange(m.Moments());
				list.Add("");
				if(TesterView21.Enabled)list.Add(MatchForecast(m));
				list.Add(MatchFigures(m));
				list.AddRange(m.ShotDetails());
			}
			int[] array = new int[2] { 0, 1 };
			foreach (int side in array)
			{
				list.Add("");
				list.Add(Hockey.Clubs[m.TeamAt(side)]);
				List<MatchPlayer> squad = m.Squad;
				Func<MatchPlayer, bool> predicate = (MatchPlayer p) => p.Side == side && p.Played;
				foreach (MatchPlayer item6 in from p in squad.Where(predicate)
					orderby p.IceSeconds descending
					select p)
				{
					list.Add("№" + item6.Jersey + " " + item6.Name + " · " + MatchPlayer.Clock(item6.IceSeconds) + (item6.Goalie ? (" · " + PositionStats.KeeperLine(new MatchPlayer[1] { item6 })) : (" · " + item6.Goals + " Г + " + item6.Assists + " П")));
				}
			}
			if (m.DetailedActions)
			{
				list.Add("");
				list.Add("Действия игроков");
				list.AddRange(m.ActionSummary());
			}
			list.Add("");
			list.AddRange(m.Events);
			MatchReportBox matchReportBox = new MatchReportBox();
			form.Controls.Add(matchReportBox);
			matchReportBox.Display(string.Join("\r\n", list), false);
			Button button = RinkButton(form, () => m);
			button.Dock = DockStyle.Bottom;
			button.Enabled = m.FrameCount > 0;
			form.Controls.Add(button);
			ShowDesk(form, delegate
			{
				var summary = CurrentSummary(m);
				if (summary != null)
				{
					form.Close();
					ShowMatchSummary(summary);
				}
			});
		}

		private void OpenLeague()
		{
			Form f = new Form
			{
				Text = "Сезон КХЛ",
				Size = new Size(980, 770),
				MinimumSize = new Size(760, 640),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			TabControl tabs = new TabControl
			{
				Dock = DockStyle.Fill
			};
			TabPage tabPage = new TabPage("Календарь");
			TabPage tabPage2 = new TabPage("Таблица");
			TabPage tabPage3 = new TabPage("Кубок Гагарина");
			TabPage honours = new TabPage("Награды");
			TabPage coaches = new TabPage("Вклад тренера");
			TabPage stats = new TabPage("Статистика игроков");
			ScoringTable leaders = new ScoringTable();
			stats.Controls.Add(leaders);
			tabs.TabPages.AddRange(new TabPage[6] { tabPage, tabPage2, tabPage3, honours, coaches, stats });
			Func<TabPage, string[], ListView> func = delegate(TabPage page, string[] columns)
			{
				ListView listView = new ListView
				{
					View = View.Details,
					FullRowSelect = true,
					Dock = DockStyle.Fill,
					HideSelection = false
				};
				string text;
				ListView.ColumnHeaderCollection columns2;
				int width;
				for (int i = 0; i < columns.Length; columns2.Add(text, width), i++)
				{
					text = columns[i];
					columns2 = listView.Columns;
					if (!(text == "Хозяева"))
					{
						switch (text)
						{
						default:
							width = 70;
							continue;
						case "Дата":
							width = 92;
							continue;
						case "Стадия":
							width = 160;
							continue;
						case "Гости":
						case "Клуб":
							break;
						}
					}
					width = 165;
				}
				page.Controls.Add(listView);
				return listView;
			};
			ListView prizes = func(honours, new string[3] { "Номинация", "Игрок", "Результат" });
			prizes.Columns[0].Width = 205;
			prizes.Columns[1].Width = 245;
			prizes.Columns[2].Width = 330;
			ComboBox source = Choice(new string[2] { "Выбранный сезон карьеры", "КХЛ 2025/26 · реальные итоги" });
			source.Dock = DockStyle.Top;
			honours.Controls.Add(source);
			Label prizeNote = new Label
			{
				Dock = DockStyle.Top,
				Height = 40
			};
			honours.Controls.Add(prizeNote);
			ListView impacts = func(coaches, new string[3] { "Тренер", "Минуты", "Δ xG за 60" });
			impacts.Columns[0].Width = 235;
			impacts.Columns[1].Width = 110;
			impacts.Columns[2].Width = 130;
			coaches.Controls.Add(new Label
			{
				Dock = DockStyle.Top,
				Height = 48,
				Text = "Разница xG с другими тренерами в сходных сменах: сила пятёрок, зона, большинство, счёт и домашний лёд. Малые выборки приближены к нулю. Общий эффект тренера и команды."
			});
			ListView schedule = func(tabPage, new string[7] { "Дата", "Хозяева", "Гости", "Счёт", "Стадия", "Результат", "Архив" });
			// Make replay availability visible directly next to the score even
            // when the user has narrowed the calendar or enlarged the font.
            schedule.Columns[6].DisplayIndex = 4;
            Action fitCalendar = () =>
            {
                bool narrow = schedule.ClientSize.Width < 920;
                var widths = narrow ? new[] { 86, 144, 144, 62, 153, 85, 78 }
                                    : new[] { 92, 165, 165, 70, 160, 112, 94 };
                double scale = Math.Max(1, schedule.Font.Height / 18.0);
                for (int i = 0; i < widths.Length; i++)
                {
                    int width = (int)Math.Ceiling(widths[i] * scale);
                    if (schedule.Columns[i].Width != width) schedule.Columns[i].Width = width;
                }
            };
            schedule.SizeChanged += delegate { fitCalendar(); };
            schedule.FontChanged += delegate { fitCalendar(); };
            fitCalendar();
			HockeyMonth month = new HockeyMonth(game)
			{
				Visible = false,
				Dock = DockStyle.Fill
			};
			tabPage.Controls.Add(month);
			Button toggle = new Button
			{
				AutoSize = true
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.Dock = DockStyle.Bottom;
			flowLayoutPanel.Height = 69;
			flowLayoutPanel.AutoScroll = true;
			flowLayoutPanel.Padding = new Padding(4);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			Fixture fixture = game.NextClubGame();
			DateTimePicker picker = new DateTimePicker
			{
				Format = DateTimePickerFormat.Short,
				Width = 113,
				Value = ((fixture == null) ? game.Date.AddDays(1.0) : Fixture.Start.AddDays(fixture.Day))
			};
			Button skip = new Button
			{
				Text = "Симулировать до даты",
				AutoSize = true
			};
			PeriodGame selectedSummary = null;
			var summaryButton = new Button
			{
				Name = "CalendarMatchSummary",
				Text = "Итоги матча",
				AutoSize = true,
				Visible = false,
				Enabled = false
			};
			Action<PeriodGame> selectSummary = m =>
			{
				selectedSummary = m;
				summaryButton.Enabled = selectedSummary != null;
				summaryButton.Text = m != null && !m.SummaryOnly ? "Протокол матча" : "Итоги матча";
			};
			summaryButton.Click += delegate
			{
				ShowMatchResult(selectedSummary);
			};
			flowLayoutPanel2.Controls.Add(toggle);
			flowLayoutPanel2.Controls.Add(summaryButton);
			flowLayoutPanel2.Controls.Add(picker);
			flowLayoutPanel2.Controls.Add(skip);
			var calendarTip = new Label
			{
				AutoSize = true,
				Margin = new Padding(6, 7, 0, 0)
			};
			flowLayoutPanel2.Controls.Add(calendarTip);
			tabPage.Controls.Add(flowLayoutPanel2);
			LeagueStandings ranking = new LeagueStandings();
			tabPage2.Controls.Add(ranking);
			ListView series = func(tabPage3, new string[4] { "Стадия", "Хозяева", "Гости", "Серия" });
			ComboBox clubFilter = Choice(new string[1] { "Все клубы" }.Concat(game.OfficeNames7()).ToArray());
			clubFilter.Dock = DockStyle.Top;
			clubFilter.SelectedIndex = game.Lower7(game.Club)?0:Array.IndexOf(game.Offices7.ToArray(),game.Club) + 1;
			tabPage.Controls.Add(clubFilter);
			FlowLayoutPanel flowLayoutPanel3 = new FlowLayoutPanel();
			flowLayoutPanel3.Dock = DockStyle.Bottom;
			flowLayoutPanel3.Height = 54;
			flowLayoutPanel3.Padding = new Padding(5);
			flowLayoutPanel3.AutoScroll = true;
			FlowLayoutPanel flowLayoutPanel4 = flowLayoutPanel3;
			flowLayoutPanel4.Controls.Add(new Label
			{
				Text = "Вратарь на ближайшую игру",
				AutoSize = true,
				Margin = new Padding(2, 7, 5, 0)
			});
			Player[] keepers = game.Players.Where((Player p) => p.Team == game.Club && p.Position == "Вратарь").ToArray();
			bool updatingGoalies = false;
			ComboBox goalie = Choice(new string[1] { "Выбор тренера" }.Concat(keepers.Select((Player p) => p.Name)).ToArray());
			goalie.Width = 175;
			goalie.SelectedIndex = Array.FindIndex(keepers, (Player p) => p.Id == game.NextStartingGoalie) + 1;
			flowLayoutPanel4.Controls.Add(goalie);
			Button advance = new Button
			{
				Text = "Следующий день",
				AutoSize = true
			};
			flowLayoutPanel4.Controls.Add(advance);
			Label date = new Label
			{
				AutoSize = true,
				Margin = new Padding(7, 7, 0, 0)
			};
			flowLayoutPanel4.Controls.Add(date);
			Label cupNote = new Label
			{
				Dock = DockStyle.Top,
				Height = 32,
				Padding = new Padding(4)
			};
			tabPage3.Controls.Add(cupNote);
			ComboBox seasonChoice = new ComboBox
			{
				Dock = DockStyle.Top,
				DropDownStyle = ComboBoxStyle.DropDownList
			};
			int shownYear = game.SeasonYear;
			int lastYear = 0;
			bool fillingYears = false;
			Action render = delegate
			{
				if (lastYear != game.SeasonYear)
				{
					foreach(string n in game.OfficeNames7())if(!clubFilter.Items.Contains(n))clubFilter.Items.Add(n);
					fillingYears = true;
					seasonChoice.Items.Clear();
					foreach (int item in game.PastSeasons.Select((SeasonBook b) => b.Year).Concat(new int[1] { game.SeasonYear }).Reverse())
					{
						seasonChoice.Items.Add(Career.SeasonName(item));
					}
					shownYear = (lastYear = game.SeasonYear);
					seasonChoice.SelectedIndex = 0;
					fillingYears = false;
				}
				f.Text = "Сезон КХЛ " + Career.SeasonName(shownYear);
				List<CupSeries> list = game.Bracket(shownYear);
				IEnumerable<PeriodGame> enumerable = game.SeasonMatches(shownYear);
				if (tabs.SelectedTab == stats)
				{
					leaders.ShowSeason(enumerable, game.Khl7(shownYear));
				}
				if (tabs.SelectedTab == honours)
				{
					bool flag = source.SelectedIndex == 1;
					bool flag2 = list.Any((CupSeries p) => p.Stage == 5 && p.Champion() >= 0);
					prizeNote.Text = (flag ? "Итоги КХЛ. Лидер по передачам — статистическая категория." : ((flag2 ? "Лауреаты сезона. " : "Текущие лидеры регулярного чемпионата. ") + "Вратарь: от 900 минут, сейвы сверх среднего."));
					prizes.Items.Clear();
					if(!flag && game.Closed5(shownYear)!=null)prizeNote.Text="Аналоги призов КХЛ определяет игровая модель. Дополнительные номинации отмечены словом «игра».";
					if(!flag && flag2 && game.Closed5(shownYear)==null)prizeNote.Text="Сохранение без наград. Лидеры определены по доступным матчам.";
					foreach (string[] item2 in flag ? SeasonHonours.History : game.Honours5(shownYear,enumerable))
					{
						prizes.Items.Add(new ListViewItem(item2));
					}
				}
				if (tabs.SelectedTab == coaches)
				{
					impacts.Items.Clear();
					foreach (string[] item3 in CoachImpact.Rows(enumerable))
					{
						impacts.Items.Add(new ListViewItem(item3));
					}
				}
				updatingGoalies = true;
				keepers = game.Players.Where((Player p) => p.Team == game.Club && p.Position == "Вратарь").ToArray();
				goalie.Items.Clear();
				goalie.Items.Add("Выбор тренера");
				Player[] array = keepers;
				foreach (Player player in array)
				{
					goalie.Items.Add(player.Name + ((player.ReturnDay > game.Day) ? " · травма" : ""));
				}
				goalie.SelectedIndex = Array.FindIndex(keepers, (Player p) => p.Id == game.NextStartingGoalie) + 1;
				updatingGoalies = false;
				advance.Text = (game.PendingFixtures ? "Играть сегодня" : "Следующий день");
				date.Text = game.DateOf(game.Day);
				int filter = clubFilter.SelectedIndex<=0 ? -1 : game.Offices7.ElementAt(clubFilter.SelectedIndex-1);
				DateTime dateTime = new DateTime(game.SeasonYear + 2, 7, 31);
				Button button = skip;
				bool enabled = (picker.Enabled = game.Date < dateTime);
				button.Enabled = enabled;
				if (skip.Enabled)
				{
					picker.MaxDate = dateTime;
					picker.MinDate = game.Date.AddDays(1.0);
				}
				Dictionary<string, PeriodGame> dictionary = enumerable.Where((PeriodGame m) => m.Stage != 0).ToDictionary((PeriodGame m) => m.Day + "|" + m.Home + "|" + m.Visitors);
				List<int[]> list2 = (from x in game.Schedule(shownYear)
					select new int[4] { x.Day, x.Home, x.Away, 1 }).ToList();
				list2.AddRange(from m in enumerable
					where m.Stage >= 2
					select new int[4] { m.Day, m.Home, m.Visitors, m.Stage });
				list2.AddRange(from s in list
					where s.Champion() < 0
					select new int[4]
					{
						s.NextDay(),
						s.Venue(),
						(s.Venue() == s.Home) ? s.Away : s.Home,
						s.Stage
					});
				month.RefreshMonth(shownYear, filter, list2, dictionary);
				month.Visible = game.MonthCalendar;
				schedule.Visible = !game.MonthCalendar;
				toggle.Text = (game.MonthCalendar ? "Списком" : "По месяцам");
				bool pastSeason = shownYear < game.SeasonYear;
				selectSummary(null);
				summaryButton.Visible = true;
				picker.Visible = skip.Visible = !pastSeason;
				calendarTip.Text = !pastSeason ? "Симуляция остановится до матчей выбранного дня."
					: game.MonthCalendar ? "Дважды щёлкните по дате, чтобы посмотреть матчи дня."
					: SummaryNotice;
				schedule.BeginUpdate();
				schedule.Items.Clear();
				ListViewItem listViewItem = null;
				foreach (int[] item4 in from v in list2
					where filter < 0 || v[1] == filter || v[2] == filter
					orderby v[0]
					select v)
				{
					PeriodGame value;
					dictionary.TryGetValue(item4[0] + "|" + item4[1] + "|" + item4[2], out value);
					string text = ((value == null) ? "—" : (value.Score[0] + ":" + value.Score[1] + (value.Forfeit ? " тех." : (value.Shootout ? " Б" : ((value.OvertimeSeconds > 0) ? " ОТ" : "")))));
					ListViewItem listViewItem2 = new ListViewItem(new string[7]
					{
						game.DateOf(item4[0]),
						Hockey.Clubs[item4[1]],
						Hockey.Clubs[item4[2]],
						text,
						Career.StageName(item4[3]),
						"",
						value == null ? "" : value.SummaryOnly ? "Итоги" : value.FrameCount > 0 ? "Повтор" : "Протокол"
					})
					{
						Tag = value,
						Name = item4[0].ToString()
					};
					schedule.Items.Add(listViewItem2);
					if (value != null)
					{
						int num2 = ((filter < 0) ? game.Club : filter);
						if ((value.Home == num2 || value.Visitors == num2) && value.Score[0] != value.Score[1])
						{
							bool flag4 = value.Home == num2 == value.Score[0] > value.Score[1];
							listViewItem2.ForeColor = (flag4 ? Color.DarkGreen : Color.DarkRed);
							listViewItem2.BackColor = (flag4 ? Color.Honeydew : Color.MistyRose);
							listViewItem2.SubItems[5].Text = (flag4 ? "Победа" : "Поражение");
							listViewItem2.UseItemStyleForSubItems = false;
							foreach (ListViewItem.ListViewSubItem subItem in listViewItem2.SubItems)
							{
								subItem.ForeColor = listViewItem2.ForeColor;
								subItem.BackColor = listViewItem2.BackColor;
							}
						}
					}
					if (listViewItem == null && item4[0] >= game.Day)
					{
						listViewItem = listViewItem2;
					}
				}
				schedule.EndUpdate();
				if (listViewItem != null)
				{
					schedule.TopItem = listViewItem;
				}
				ranking.ShowRows(game.Standings(shownYear));
				series.Items.Clear();
				foreach (CupSeries item5 in list)
				{
					series.Items.Add(new ListViewItem(new string[4]
					{
						Career.StageName(item5.Stage),
						Hockey.Clubs[item5.Home],
						Hockey.Clubs[item5.Away],
						item5.Wins(item5.Home) + ":" + item5.Wins(item5.Away)
					}));
				}
				CupSeries cupSeries = list.FirstOrDefault((CupSeries p) => p.Stage == 5);
				cupNote.Text = ((cupSeries != null && cupSeries.Champion() >= 0) ? ("Обладатель Кубка Гагарина — " + Hockey.Clubs[cupSeries.Champion()]) : ((list.Count > 0) ? "Серии до четырёх побед." : "После регулярного чемпионата выходят по восемь клубов от каждой конференции."));
			};
			toggle.Click += delegate
			{
				Change(delegate
				{
					game.MonthCalendar = !game.MonthCalendar;
					return "";
				});
			};
			month.PickDay = delegate(int d)
			{
				if (shownYear < game.SeasonYear || d <= game.Day)
				{
					int team = clubFilter.SelectedIndex<=0 ? -1 : game.Offices7.ElementAt(clubFilter.SelectedIndex-1);
					var results = game.MatchesOn(d).Where(m => m.Stage > 0 &&
						(team < 0 || m.Home == team || m.Visitors == team)).Take(2).ToArray();
					selectSummary(results.Length == 1 ? results[0] : null);
					return;
				}
				selectSummary(null);
				if (picker.Enabled && d > game.Day)
				{
					picker.Value = Fixture.Start.AddDays(d);
				}
			};
			month.ShowGames = delegate(int d)
			{
				if (game.MonthCalendar)
				{
					toggle.PerformClick();
					ListViewItem listViewItem = schedule.Items.Cast<ListViewItem>().FirstOrDefault((ListViewItem x) => x.Name == d.ToString());
					if (listViewItem != null)
					{
						schedule.SelectedItems.Clear();
						listViewItem.Selected = true;
						listViewItem.EnsureVisible();
						schedule.Focus();
					}
				}
			};
			schedule.SelectedIndexChanged += delegate
			{
				selectSummary(schedule.SelectedItems.Count == 1 ? schedule.SelectedItems[0].Tag as PeriodGame : null);
				if (schedule.SelectedItems.Count != 0 && picker.Enabled)
				{
					int num = int.Parse(schedule.SelectedItems[0].Name);
					if (num > game.Day)
					{
						picker.Value = Fixture.Start.AddDays(num);
					}
				}
			};
			skip.Click += delegate
			{
				RunCalendar(f, (picker.Value.Date - Fixture.Start).Days);
			};
			schedule.DoubleClick += delegate
			{
				if (schedule.SelectedItems.Count == 1) ShowMatchResult(schedule.SelectedItems[0].Tag as PeriodGame);
			};
			goalie.SelectedIndexChanged += delegate
			{
				if (!updatingGoalies)
				{
                    Decide231(NewOrder231("goalie",goalie.SelectedIndex>0?keepers[goalie.SelectedIndex-1]:null));
				}
			};
			advance.Click += delegate
			{
				ManualDay(f);
			};
			source.SelectedIndexChanged += delegate
			{
				render();
			};
			tabs.SelectedIndexChanged += delegate
			{
				render();
			};
			clubFilter.SelectedIndexChanged += delegate
			{
				render();
			};
			seasonChoice.SelectedIndexChanged += delegate
			{
				if (!fillingYears && seasonChoice.SelectedIndex >= 0)
				{
					shownYear = game.SeasonYear - seasonChoice.SelectedIndex;
					render();
				}
			};
			f.Controls.Add(tabs);
			f.Controls.Add(seasonChoice);
			f.Controls.Add(flowLayoutPanel4);
			f.Shown += delegate
			{
				render();
			};
			ShowDesk(f, render);
		}

		private void BuildTraining(TabControl tabs)
		{
			TabPage tabPage = new TabPage("Тренировки");
			tabPage.BackColor = Color.White;
			TabPage tabPage2 = tabPage;
			tabs.TabPages.Add(tabPage2);
			Title(LabelAt(tabPage2, "Тренировки", 16, 12, 270, 36), 16);
			plan = Choice(new string[1] { "По решению тренера" }.Concat(Career.Loads).ToArray());
			Place(tabPage2, plan, 290, 15, 230, 30);
			Place(tabPage2, trainingInfo, 16, 56, 945, 70);
			SetupTable(practiceList);
			string[] array = new string[6] { "Хоккеист", "Усталость", "Игровая форма", "Ритм", "Допуск", "Акклиматизация" };
			int[] array2 = new int[6] { 207, 103, 158, 78, 135, 190 };
			for (int i = 0; i < array.Length; i++)
			{
				practiceList.Columns.Add(array[i], array2[i]);
			}
			Place(tabPage2, practiceList, 16, 132, 945, 369);
			plan.SelectedIndexChanged += delegate
			{
				if (!showingPlan && game != null && plan.SelectedIndex >= 0)
				{
                    Decide231(NewOrder231("load",option:plan.SelectedIndex-1));
				}
			};
		}

		private void ShowPractice()
		{
			showingPlan = true;
			try
			{
				plan.SelectedIndex = game.PracticePlan[game.Club] + 1;
			}
			finally
			{
				showingPlan = false;
			}
			int num = game.LoadFor(game.Club);
			trainingInfo.Text = "План на " + game.DateOf(game.Day) + " · " + Career.Loads[num] + ". Участники матча освобождены от тренировки в день игры.\r\nИнтенсивные занятия повышают форму и риск травмы. При перегрузке прогресс замедляется. Восстановление снижает усталость, но не даёт тренировочного прогресса.";
			practiceList.BeginUpdate();
			practiceList.Items.Clear();
			foreach (Player item in from p in game.Players
				where p.Team == game.Club
				orderby p.Name
				select p)
			{
				practiceList.Items.Add(new ListViewItem(new string[6]
				{
					item.Name,
					item.Fatigue.ToString("F0"),
					Career.FormNames[item.FormTier()],
					item.Rhythm.ToString("F0"),
					(item.ReturnDay > game.Day) ? game.Return63(item) : "Готов",
					item.JetLagText()
				}) { Tag=item });
			}
			practiceList.EndUpdate();
		}

		private void ShowPortrait(Player p)
		{
			string text = ((p == null) ? null : p.Id);
			if ((string)portrait.Tag == text)
			{
				return;
			}
			Panel panel = rosterCard.Parent as Panel;
			if (panel != null)
			{
				panel.AutoScrollPosition = Point.Empty;
			}
			Image image = portrait.Image;
			portrait.Image = null;
			if (image != null)
			{
				image.Dispose();
			}
			portrait.Tag = text;
			if (text == null || Path.GetFileName(text) != text)
			{
				return;
			}
			string text2 = Mammoth9.Portrait(text);
			if (File.Exists(text2))
			{
				try
				{
					using (Image original = Image.FromFile(text2))
					{
						portrait.Image = new Bitmap(original);
					}
				}
				catch (ArgumentException)
				{
				}
				catch (IOException)
				{
				}
				catch (OutOfMemoryException)
				{
				}
			}
			portrait.AccessibleName = p.Name;
		}

        private void EditNumber(Player p)
        {
            if(p==null || p.Team!=game.Club)return;
            var order=NewOrder231("number",p);
            SportPresentation231.Number(this,new PlayerRow{Id=p.Id,Name=p.Name,Jersey=p.Jersey},
                game.Players.Where(x=>x.Team==game.Club && x!=p).Select(x=>x.Jersey),
                n=>Decide231(order.With(n)));
        }

		private void ConsultHead()
		{
			if (FocusDesk("Обсудить кандидата со штабом")) return;
			Form dlg = new Form
			{
				Text = "Обсудить кандидата со штабом",
				ClientSize = new Size(750, 412),
				MinimumSize = new Size(590, 350),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			ComboBox pick = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList,
				AutoCompleteSource = AutoCompleteSource.ListItems, AutoCompleteMode = AutoCompleteMode.SuggestAppend };
			LinkLabel note = new LinkLabel();
			PlaceLinkedText(dlg, note, 12, 42, 722, 304);
			note.Parent.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
			var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50 };
			var profile = new Button { Text = "Профиль", Width = 118, Height = 36 };
			var scout = new Button { Text = "Дать задание скауту", Width = 185, Height = 36 };
			var offer = new Button { Text = "К переговорам", Width = 198, Height = 36 };
			bar.Controls.AddRange(new Control[]{ profile, scout, offer });
			dlg.Controls.Add(bar);
			dlg.Controls.Add(pick);
			string[] ids = Array.Empty<string>();
			StaffLead86[] leads = Array.Empty<StaffLead86>();
			Player Current() => pick.SelectedIndex < 0 || pick.SelectedIndex >= ids.Length ?
				null : game.ScoutTarget36(ids[pick.SelectedIndex]);
			void Describe()
			{
				var p = Current();
				profile.Enabled = scout.Enabled = offer.Enabled = p != null;
				if (p == null)
				{
					SetLinkedText(note, "Список изменился. Выберите игрока заново.");
					return;
				}
				bool own = p.Team == game.Club;
				var lead = leads.FirstOrDefault(x => x.Id == p.Id) ?? game.StaffLeadFor86(p);
				string heading = p.Name + " · " + game.ClubNameV2(p) + " · " + game.Date.ToString("dd.MM.yyyy");
				SetLinkedText(note, heading + "\r\n" + lead.Reason + (own ? "" : "\r\n\r\n" + game.CoachOpinion(p)) +
					"\r\n\r\n" + lead.Route + " · " + lead.Terms);
				scout.Enabled = Projection.Actions82(game,p).HasFlag(PlayerOptions231.Scout);
				offer.Text = own ? "Открыть резерв" : "К переговорам";
				offer.Enabled = own || OfferIssue36(p) == null;
			}
			void RefreshPool()
			{
				string selected = Current()?.Id;
				leads = game.StaffShortlist86();
				var players = game.StaffPool86().OrderBy(x => x.Name).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray();
				pick.BeginUpdate();
				try
				{
					pick.Items.Clear();
					ids = leads.Select(x => x.Id).Concat(players.Select(x => x.Id)).ToArray();
					foreach (var lead in leads)
						pick.Items.Add("Совет штаба · " + game.ScoutTarget36(lead.Id).Name + " · " + lead.Route);
					pick.Items.AddRange(players.Select(p => p.Name + " · " + p.Position).ToArray());
					pick.SelectedIndex = selected == null ? (ids.Length == 0 ? -1 : 0) : Array.IndexOf(ids,selected);
					if (pick.SelectedIndex < 0) Describe();
				}
				finally { pick.EndUpdate(); }
			}
			pick.SelectedIndexChanged += (s,e) => Describe();
			profile.Click += (s,e) => OpenProfile(Current(), dlg);
			scout.Click += (s,e) => { var p = Current(); if (p != null) OpenScoutPickerV2(p); };
			offer.Click += delegate
			{
				var p = Current();
				if (p == null) return;
				if (p.Team != game.Club) OpenNegotiation36(p);
				else if (game.Reserve82.Contains(p)) CapForPlayer36(p);
				else FocusRoster42(p);
				dlg.Close();
			};
			RefreshPool();
			ShowDesk(dlg, RefreshPool);
		}

		private void OpenStaffMarket(int roleFilter = -1)
		{
			if (FocusDesk("Рынок тренерского штаба"))
			{
				if (roleFilter >= 0)
				{
					FlowLayoutPanel flowLayoutPanel = Desks.First((Form x) => x.Text == "Рынок тренерского штаба").Controls.OfType<FlowLayoutPanel>().First();
					flowLayoutPanel.Controls.OfType<Button>().Single().PerformClick();
					flowLayoutPanel.Controls.OfType<ComboBox>().First().SelectedIndex = roleFilter + 1;
				}
				return;
			}
			Form form = new Form
			{
				Text = "Рынок тренерского штаба",
				ClientSize = new Size(965, 640),
				MinimumSize = new Size(650, 520),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			SortableTable table = new SortableTable
			{
				Dock = DockStyle.Fill
			};
			SetupTable(table);
			string[] array = new string[] { "Специалист", "Должность", "Оценка", NhlMoney82.Caption(game.Club,"Запрос, млн ₽"), "Статус", "Профиль" };
			int[] array2 = new int[] { 172, 176, 80, 115, 218, 176 };
			for (int num = 0; num < array.Length; num++)
			{
				table.Columns.Add(array[num], array2[num]);
			}
			table.Columns[5].DisplayIndex = 2;
			TrackTable41(table, "coaches");
			ComboBox filter = Choice(new[] { "Весь рынок", "Свободные главные", "ВХЛ", "НХЛ", "Другие зарубежные лиги", "Штаб КХЛ", "Бывшие игроки",
				"После паузы", "Главные МХЛ", "Кандидаты в и. о." });
			filter.Dock = DockStyle.Top;
			FlowLayoutPanel flowLayoutPanel2 = new FlowLayoutPanel();
			flowLayoutPanel2.Dock = DockStyle.Top;
			flowLayoutPanel2.AutoSize = true;
			flowLayoutPanel2.Padding = new Padding(4);
			FlowLayoutPanel flowLayoutPanel3 = flowLayoutPanel2;
			TextBox search = new TextBox
			{
				Width = 140
			};
			ComboBox job = Choice(new string[1] { "Любая должность" }.Concat(StaffCandidate.Roles).ToArray());
			job.Width = 182;
			job.SelectedIndex = roleFilter + 1;
			NumericUpDown skillLow = Number(0, 100);
			NumericUpDown skillHigh = Number(0, 100);
			skillHigh.Value = 100m;
			NumericUpDown feeLow = Number(0, 1000);
			NumericUpDown feeHigh = Number(0, 1000);
			feeHigh.Value = 1000m;
			NumericUpDown[] array3 = new NumericUpDown[4] { skillLow, skillHigh, feeLow, feeHigh };
			foreach (NumericUpDown numericUpDown in array3)
			{
				numericUpDown.Width = 58;
			}
			Button button = new Button();
			button.Text = "Сброс";
			button.AutoSize = true;
			Button button2 = button;
			flowLayoutPanel3.Controls.AddRange(new Control[10]
			{
				Line("Имя"),
				search,
				job,
				Line("Рейтинг от / до"),
				skillLow,
				skillHigh,
				Line(NhlMoney82.Caption(game.Club,"млн ₽/год от / до")),
				feeLow,
				feeHigh,
				button2
			});
			TextBox details = new TextBox
			{
				Dock = DockStyle.Bottom,
				Height = 126,
				Multiline = true,
				ReadOnly = true,
				ScrollBars = ScrollBars.Vertical,
				BackColor = Color.White
			};
			Button dossier = new Button
			{
				Dock = DockStyle.Bottom,
				Height = 32,
				Text = "Досье тренера"
			};
			Button sign = new Button
			{
				Dock = DockStyle.Bottom,
				Height = 38,
				Text = "Заключить контракт на 365 дней"
			};
			var temporary=new Button {Dock=DockStyle.Bottom,Height=36,Text="Пригласить и. о."};
			var trials=new Dictionary<string,ClubRow23>();
			Func<StaffCandidate> selected = () => (table.SelectedItems.Count != 0) ? (table.SelectedItems[0].Tag as StaffCandidate) : null;
			Action show = delegate
			{
				StaffCandidate p = selected();
				ClubRow23 quote=null;
				if(p!=null)trials.TryGetValue(p.Name,out quote);
				temporary.Enabled=quote?.Key!=null;
				temporary.Text=quote?.Key==null?"Пробный срок недоступен":quote.Submit+" · 6 матчей";
				StaffContract staffContract = ((p == null) ? null : game.StaffDeals.FirstOrDefault((StaffContract d) => d.Name == p.Name));
				CoachCard coachCard = ((p == null) ? null : CoachCard.Find(p.Name));
				dossier.Enabled = p != null;
				sign.Enabled = p != null && game.StaffAvailability232(game.Club,p,staffContract)==null;
				sign.Text = ((staffContract == null) ? "Заключить контракт на 365 дней" : "Переговоры с клубом");
				details.Text = ((p == null) ? "Выберите специалиста." : (((p.Role != 0) ? ("Подготовка по направлению «" + StaffCandidate.Roles[p.Role] + "», " + game.Grade(p) + "/100.") : ((p.Profile == 0) ? "Атакующие сочетания и больше времени лидерам." : "Скорость, отбор и равномерная ротация.")) + "\r\nГодовой оклад " + ClubMoney86.Amount(game.Club,p.Price*1000000L) + " списывается при подписании. Новый специалист занимает место действующего. Игровые кандидаты."));
				if (p != null && p.Role == 5)
				{
					details.Text = "Финансовый советник • " + p.Skill + "/100. На рынке игроков оценит зарплату и компенсацию. В «Экономика → Продажи» появится диапазон цен с обоснованием. Повышает точность оценки цены сделки и учитывает риски долгих контрактов. У клуба ИИ влияет на ставки и резерв бюджета. Стоимость за год списывается при подписании.";
				}
				if (coachCard != null)
				{
					details.Text = coachCard.Groups + "\r\nОсновной стиль — " + Hockey.Styles[coachCard.Preferred] + ". Оклад " + ClubMoney86.Amount(game.Club,p.Price*1000000L) + " за год.";
				}
				if (p != null && p.Role == 0)
				{
					TextBox textBox = details;
					object text = textBox.Text;
					textBox.Text = string.Concat(text, "\r\n", string.Join(" · ", Hockey.Styles.Select((string style, int i) => style + " " + Math.Min(99, p.StyleRating(i) + game.ChangeOf(p.Name)))), "\r\nГибкость ", (coachCard != null) ? coachCard.Flex : (p.Skill - 5), " · общение ", p.Skill, ".");
				}
				if (p != null && staffContract == null && p.Origin != null)
				{
					details.Text = NhlMoney82.Caption(game.Club,game.ExternalTerms(p)) + "\r\n" +
						(coachCard==null ? StaffPool18.Background(p) : coachCard.CareerNote + "\r\n" + coachCard.Groups);
					sign.Text = "Условия найма";
				}
				if (p != null)
				{
					TextBox textBox2 = details;
					textBox2.Text = (p.Role == 5 ? "" : Career.SpecialtyNote41(p) + "\r\n") + textBox2.Text + "\r\n" + game.Evaluation(p);
					if(quote!=null)details.Text=quote.Info+"\r\n"+details.Text;
				}
			};
			Action refresh = delegate
			{
				table.Items.Clear();
				trials.Clear();
				temporary.Visible=game.Post23(game.Club,0)==null && !game.Suspended16(game.Club);
				if(game.Post23(game.Club,0)==null && !game.Suspended16(game.Club))
				{
					var page=ClubBoard23.Read232(game.Local232(),"staff",game.SeasonYear,"",0);
					foreach(var offer in page.Rows.Where(r=>r.Key?.StartsWith("staff/trial-")==true ||
						r.Key?.StartsWith("staff/invite-")==true || r.Cells.Length>4 && r.Cells[0]=="Пригласить и. о."))
						trials[offer.Cells[1]]=offer;
				}
				foreach (StaffCandidate p in game.PeopleMarket.GroupBy(p=>Career.PersonKey18(p.Name)).Select(g=>g.First()))
				{
					if (p.Role == 5 || !p.Name.Contains(" · "))
					{
						StaffContract staffContract = game.StaffDeals.FirstOrDefault((StaffContract x) => x.Name == p.Name);
						if (p.Role != 5 || p.Native != game.Club || staffContract != null)
						{
							int num4 = game.Grade(p);
							int num5 = game.Request23(p,staffContract);
							if ((job.SelectedIndex <= 0 || p.Role == job.SelectedIndex - 1) && FoldName(p.Name).Contains(FoldName(search.Text.Trim())) && !((decimal)num4 < skillLow.Value) && !((decimal)num4 > skillHigh.Value) && !((decimal)num5 < feeLow.Value) && !((decimal)num5 > feeHigh.Value))
							{
								string text = game.MarketOrigin(p);
								if (StaffFilter18(filter.SelectedIndex,p,staffContract,text,trials.ContainsKey(p.Name)))
								{
									table.Items.Add(new ListViewItem(new string[6]
									{
										p.Name,
										StaffCandidate.Roles[p.Role],
										num4.ToString(),
										num5.ToString(),
										(staffContract != null) ? (Hockey.Clubs[staffContract.Club] + " до " + game.DateOf(staffContract.Until)) :
											(text==StaffPool18.Break ? (game.CanApproach(p)?"Пауза · готов вернуться":"Пауза · отказ") :
											(p.Origin == null || text == "Свободен") ? "Свободен" : (text + " · " + p.Employer)),
										Career.Specialty41(p)
									})
									{
										Tag = p
									});
								}
							}
						}
					}
				}
				show();
				if (table.Items.Count == 0)
				{
					details.Text = filter.SelectedIndex==9?"Для пробы нужен свободный пост главного и шесть матчей в пределах 45 дней. Повторная проба в этом сезоне недоступна.":"Нет кандидатов по выбранным условиям.";
				}
			};
			temporary.Click+=delegate
			{
				var p=selected();
				if(p!=null && trials.TryGetValue(p.Name,out var choice) && choice.Key!=null)
					ConfirmTrial18(form,choice,details);
			};
			table.SelectedIndexChanged += delegate
			{
				show();
			};
			sign.Click += delegate
			{
				StaffCandidate p = selected();
				if (p != null)
				{
					StaffContract staffContract = game.StaffDeals.FirstOrDefault((StaffContract d) => d.Name == p.Name);
					if (staffContract != null)
					{
						NegotiateStaff(p, staffContract);
					}
					else if (p.Origin != null)
					{
						OfferOutside(p);
					}
					else
					{
                        ConfirmHire232(table.FindForm(),p,null,game.Request23(p,null),game.Fee23(p,null),result=>details.Text=result);
					}
				}
			};
			dossier.Click += delegate
			{
				StaffCandidate staffCandidate = selected();
				if (staffCandidate != null)
				{
					OpenEntity(form, staffCandidate);
				}
			};
			filter.SelectedIndexChanged += delegate
			{
				refresh();
			};
			job.SelectedIndexChanged += delegate
			{
				refresh();
			};
			search.TextChanged += delegate
			{
				refresh();
			};
			NumericUpDown[] array4 = new NumericUpDown[4] { skillLow, skillHigh, feeLow, feeHigh };
			foreach (NumericUpDown numericUpDown2 in array4)
			{
				numericUpDown2.ValueChanged += delegate
				{
					refresh();
				};
			}
			button2.Click += delegate
			{
				ComboBox comboBox = job;
				int selectedIndex = (filter.SelectedIndex = 0);
				comboBox.SelectedIndex = selectedIndex;
				search.Clear();
				NumericUpDown numericUpDown3 = skillLow;
				decimal value = (feeLow.Value = 0m);
				numericUpDown3.Value = value;
				skillHigh.Value = 100m;
				feeHigh.Value = 1000m;
			};
			form.Controls.Add(table);
			form.Controls.Add(flowLayoutPanel3);
			form.Controls.Add(filter);
			form.Controls.Add(details);
			form.Controls.Add(dossier);
			form.Controls.Add(CoachJobsButton9(null,selected));
			form.Controls.Add(temporary);
			form.Controls.Add(sign);
			refresh();
			ShowDesk(form, refresh);
		}

		private void NegotiateStaff(StaffCandidate p, StaffContract deal)
		{
            Form dlg = new Form
			{
				Text = "Переговоры · " + p.Name,
				Font = Font,
				StartPosition = FormStartPosition.CenterParent,
				ClientSize = new Size(500, 230)
			};
			int seller = deal.Club;
			Label note = new Label
			{
				Text = Hockey.Clubs[seller] + " запрашивает " + ClubMoney86.Cash(game.Club,game.Fee23(p,deal)*1000000L) + " за досрочный переход."
			};
			note.SetBounds(14, 12, 465, 52);
			dlg.Controls.Add(note);
			LabelAt(dlg, NhlMoney82.Caption(game.Club,"Клубу, млн ₽"), 14, 70, 275, 28);
			LabelAt(dlg, NhlMoney82.Caption(game.Club,"Оклад за год, млн ₽"), 14, 110, 275, 28);
			NumericUpDown fee = new NumericUpDown
			{
				Maximum = Career.FeeMax232,
				Value = Math.Min(Career.FeeMax232,game.Fee23(p,deal))
			};
			NumericUpDown pay = new NumericUpDown
			{
				Minimum = 1m,
				Maximum = Career.StaffMax232,
				Value = p.Price
			};
			fee.SetBounds(300, 68, 110, 28);
			pay.SetBounds(300, 110, 110, 28);
			dlg.Controls.Add(fee);
			dlg.Controls.Add(pay);
			Button button = new Button();
			button.Text = "Сделать предложение";
			button.AutoSize = true;
			Button button2 = button;
			button2.SetBounds(14, 164, 215, 34);
			dlg.Controls.Add(button2);
			button2.Click += delegate
			{
                ConfirmHire232(dlg,p,deal,(int)pay.Value,(int)fee.Value,result=>{
                    note.Text=result;
                    if(game.StaffDeals.Any(d=>d.Club==game.Club && d.Name==p.Name))dlg.Close();
                });
			};
			ShowDesk(dlg);
		}

		private void LinkAwards()
		{
			if (medals == null)
			{
				medals = new MedalProfile(Path.Combine(Path.GetDirectoryName(savePath(0)), "profile.medals"));
			}
			Career tracked = game;
			if (noticeOwner != game)
			{
				if (noticeOwner != null)
				{
					noticeOwner.NotifyAward = null;
					noticeOwner.NewAward = null;
				}
				notifications.Clear();
				if (notice != null)
				{
					notice.Close();
				}
				noticeOwner = game;
				tracked.NewAward = EnqueueAward;
			}
			tracked.NotifyAward = delegate(int id)
			{
				try
				{
					if (!medals.Contains(tracked, id))
					{
						int[] array = (from i in Enumerable.Range(46, 5)
							where !medals.Has(i)
							select i).ToArray();
						medals.Add(tracked, id);
						int[] array2 = array;
						foreach (int id2 in array2)
						{
							if (medals.Has(id2))
							{
								EnqueueAward(id2);
							}
						}
					}
				}
				catch (IOException)
				{
					reply.Text = "Не удалось записать награду в профиль.";
				}
				catch (UnauthorizedAccessException)
				{
					reply.Text = "Нет доступа к профилю наград.";
				}
			};
		}

		private void ShowTrophies(Form owner)
		{
			Form dialog = new Form
			{
				Text = "Достижения • коллекция клуба",
				ClientSize = new Size(896, 575),
				MinimumSize = new Size(580, 400),
				Font = Font,
				StartPosition = FormStartPosition.CenterParent
			};
			ImageList art = new ImageList
			{
				ImageSize = new Size(62, 62),
				ColorDepth = ColorDepth.Depth32Bit
			};
			dialog.Disposed += delegate
			{
				art.Dispose();
			};
			FlowLayoutPanel flowLayoutPanel = new FlowLayoutPanel();
			flowLayoutPanel.AutoSize = true;
			flowLayoutPanel.Dock = DockStyle.Top;
			flowLayoutPanel.Padding = new Padding(8);
			FlowLayoutPanel flowLayoutPanel2 = flowLayoutPanel;
			ComboBox mode = Choice(new string[4] { "Эта карьера", "Общий профиль", "Хоккейные мемы", "Игры и стримеры" });
			mode.SelectedIndex = 0;
			Button reset = new Button
			{
				Text = "Сбросить выбранное",
				AutoSize = true
			};
			Label summaryLabel = Line("", 160);
			flowLayoutPanel2.Controls.AddRange(new Control[3] { mode, reset, summaryLabel });
			ListView items = new ListView
			{
				Dock = DockStyle.Fill,
				View = View.Details,
				FullRowSelect = true,
				MultiSelect = false,
				HideSelection = false,
				SmallImageList = art,
				ShowItemToolTips = true
			};
			items.Columns.Add("Награда", 345);
			items.Columns.Add("Условие", 520);
			items.SizeChanged += delegate
			{
				int num3 = items.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4;
				items.Columns[0].Width = Math.Max(225, Math.Min(345, num3 * 2 / 5));
				items.Columns[1].Width = Math.Max(180, num3 - items.Columns[0].Width);
			};
			items.OwnerDraw = true;
			items.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
			{
				e.DrawDefault = true;
			};
			items.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e)
			{
				bool selected = e.Item.Selected;
				Rectangle bounds = e.Bounds;
				using (SolidBrush brush = new SolidBrush(selected ? SystemColors.Highlight : e.Item.BackColor))
				{
					e.Graphics.FillRectangle(brush, bounds);
				}
				if (e.ColumnIndex == 0)
				{
					art.Draw(e.Graphics, bounds.Left + 3, bounds.Top + (bounds.Height - art.ImageSize.Height) / 2, e.Item.ImageIndex);
					bounds.X += art.ImageSize.Width + 4;
					bounds.Width -= art.ImageSize.Width + 4;
				}
				bounds.Inflate(-6, -1);
				TextRenderer.DrawText(e.Graphics, e.SubItem.Text, items.Font, bounds, selected ? SystemColors.HighlightText : e.Item.ForeColor, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
			};
			Label detail = new Label
			{
				Dock = DockStyle.Bottom,
				Padding = new Padding(8),
				Height = 98,
				BackColor = Color.AliceBlue,
				Text = "Выберите награду, чтобы прочитать условие. Двойной щелчок откроет значок."
			};
			items.SelectedIndexChanged += delegate
			{
				if (items.SelectedItems.Count != 0)
				{
					ListViewItem listViewItem = items.SelectedItems[0];
					detail.Text = string.Concat("№", listViewItem.Tag, " · ", listViewItem.Text, "\r\n", listViewItem.SubItems[1].Text);
				}
			};
			dialog.Controls.Add(items);
			dialog.Controls.Add(detail);
			dialog.Controls.Add(flowLayoutPanel2);
			int countAll = Career.Awards.Length;
			Image[] sheet = MedalArt.Sheets();
			dialog.Disposed += delegate
			{
				Image[] array = sheet;
				foreach (Image image in array)
				{
					if (image != null)
					{
						image.Dispose();
					}
				}
			};
			items.DoubleClick += delegate
			{
				if (items.SelectedItems.Count != 0)
				{
					int num3 = (int)items.SelectedItems[0].Tag;
					bool revealed = num3 != Mammoth9.Award || items.SelectedItems[0].ImageIndex >= countAll;
					string[] array = Career.AwardText9(num3, revealed);
					Bitmap picture = MedalArt.Icon(num3, array[3], revealed, sheet, 320);
					Form form = new Form
					{
						Text = "№" + num3 + " · " + array[1],
						ClientSize = new Size(400, 410),
						BackColor = ink
					};
					form.Controls.Add(new PictureBox
					{
						Dock = DockStyle.Fill,
						Image = picture,
						SizeMode = PictureBoxSizeMode.Zoom
					});
					form.Controls.Add(new Label
					{
						Dock = DockStyle.Bottom,
						ForeColor = Color.White,
						TextAlign = ContentAlignment.MiddleCenter,
						Height = 78,
						Padding = new Padding(8, 0, 8, 0),
						Text = array[2]
					});
					form.Disposed += delegate
					{
						picture.Dispose();
					};
					ShowDesk(form);
				}
			};
			for (int num = 0; num < 2 * countAll; num++)
			{
				int num2 = num % countAll;
				using (Bitmap value = MedalArt.Icon(num2 + 1, Career.Awards[num2][3], num >= countAll, sheet))
				{
					art.Images.Add(value);
					IntPtr handle = art.Handle;
				}
			}
			Action update = delegate
			{
				bool flag = mode.SelectedIndex == 1;
				int num3 = 0;
				items.BeginUpdate();
				items.Items.Clear();
				reset.Visible = mode.SelectedIndex < 2;
				detail.Text = "Выберите награду, чтобы прочитать условие. Двойной щелчок откроет значок.";
				for (int i = 1; i <= countAll; i++)
				{
					if (flag || i <= 45 || i > 50)
					{
						if (mode.SelectedIndex == 2)
						{
							switch (i)
							{
							case 30:
							case 51:
							case 52:
							case 53:
							case 54:
							case 55:
							case 56:
							case 57:
							case 58:
							case 59:
							case 60:
							case 61:
							case 62:
							case 63:
							case 64:
							case 65:
								break;
							default:
								continue;
							}
						}
						if (mode.SelectedIndex != 3 || i >= 66)
						{
							bool flag2 = (flag ? medals.Has(i) : game.Badges.Earned.Contains(i));
							string[] array = Career.AwardText9(i, flag2);
							if (flag2)
							{
								num3++;
							}
							ListViewItem value2 = new ListViewItem(new string[2]
							{
								array[1],
								array[2]
							}, i - 1 + (flag2 ? countAll : 0))
							{
								Tag = i,
								ToolTipText = array[2],
								BackColor = ((i > 45 && i <= 50) ? Color.LemonChiffon : (flag2 ? Color.Azure : Color.White)),
								ForeColor = (flag2 ? ink : Color.SlateGray)
							};
							items.Items.Add(value2);
						}
					}
				}
				summaryLabel.Text = num3 + " из " + items.Items.Count + (flag ? " • 5 общих" : "");
				items.EndUpdate();
			};
			mode.SelectedIndexChanged += delegate
			{
				update();
			};
			reset.Click += delegate
			{
                int target=mode.SelectedIndex;
                Desk14.Ask(dialog,"Сброс","Сбросить достижения • "+mode.Text+"? Второй раздел сохранится.",()=>{
				try
				{
					if (target == 1)
					{
						medals.Reset();
					}
					else
					{
						game.ResetAwards();
						Saves.Write(game, activeSave);
					}
					update();
				}
				catch (Exception ex)
				{
					Desk14.Note(dialog, ex.Message);
				}
                },()=>mode.SelectedIndex==target);
			};
			update();
			ShowDesk(dialog, update);
		}

		private Task RunBusyDesk(Form window)
		{
			if (busyDesk != null)
			{
				throw new InvalidOperationException("Сначала завершите текущую игровую операцию.");
			}
            busyDesk=window;
            var done=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            window.FormClosed+=(s,e)=>done.TrySetResult(true);
            try
            {
                BusyState14();
                ShowDesk(window);
                return done.Task;
            }
            catch{FinishBusyDesk();throw;}
        }

        private void FinishBusyDesk()
        {
            busyDesk=null;
            day14=false;
            if(IsDisposed || Disposing)return;
            BusyState14();
            if(exitAfterDay)
            {
                exitAfterDay=false;
                BeginInvoke(new Action(Exit14));
            }
        }

		internal void ShowDesk(Form window, Action refresh = null)
		{
			if (closingDesks)
			{
				window.Dispose();
				return;
			}
			Rectangle workingArea = Screen.FromControl(this).WorkingArea;
			int num = 28 * (Desks.Count % 6);
			window.StartPosition = FormStartPosition.Manual;
			window.Size = new Size(Math.Min(workingArea.Width, window.Width), Math.Min(workingArea.Height, window.Height));
			window.Location = new Point(Math.Max(workingArea.Left, Math.Min(workingArea.Right - window.Width, base.Left + (base.Width - window.Width) / 2 + num)), Math.Max(workingArea.Top, Math.Min(workingArea.Bottom - window.Height, base.Top + (base.Height - window.Height) / 2 + num)));
			window.MinimizeBox=true;
            window.ShowInTaskbar=true;
            Desks.Add(window);
			if (refresh != null)
			{
				sync.Add(window, refresh);
			}
			void Forget(object sender,EventArgs args)
            {
                Desks.Remove(window);
                sync.Remove(window);
                window.Disposed-=Forget;
                window.FormClosed-=Forget;
            }
            window.Disposed+=Forget;
            window.FormClosed+=Forget;
			BindPlayerActions42(window);
			try{window.Show();}catch{window.Dispose();throw;}
		}

		private void CloseDesks()
		{
			if (closingDesks)
			{
				return;
			}
			closingDesks = true;
			try
			{
                currentActions42?.Close();
                windowMenu14?.Close();
				Form[] array = Desks.ToArray();
				foreach (Form form in array)
				{
					if (!form.IsDisposed)
					{
						form.Close();
					}
				}
				Desks.Clear();
				sync.Clear();
			}
			finally
			{
				closingDesks = false;
			}
		}

		private void RefreshDesks()
		{
			KeyValuePair<Form, Action>[] array = sync.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<Form, Action> keyValuePair = array[i];
				if (!keyValuePair.Key.IsDisposed && keyValuePair.Key.Visible)
				{
					Preserve14(keyValuePair.Key,keyValuePair.Value);
				}
			}
		}

		private bool FocusDesk(string name)
		{
			Form form = Desks.FirstOrDefault((Form x) => x.Text == name);
			if (form == null)
			{
				return false;
			}
			if (form.WindowState == FormWindowState.Minimized)
			{
				form.WindowState = FormWindowState.Normal;
			}
			form.Activate();
			return true;
		}

		protected override void OnFormClosing(FormClosingEventArgs e)
		{
			base.OnFormClosing(e);
			if(!e.Cancel && !exiting14 && e.CloseReason==CloseReason.UserClosing && game!=null && ShowInTaskbar)
            {
                e.Cancel=true;
                Prompt14("Выход из игры",Running14?"Выйти после завершения текущей операции? При закрытии матча он будет доигран.":"Закрыть офис и все окна этой карьеры?",Exit14,null,true);
                return;
            }
            if (!e.Cancel && busyDesk != null)
			{
				e.Cancel = true;
				exitAfterDay = true;
				Form pending = busyDesk;
				BeginInvoke((Action)delegate
				{
					if (pending==busyDesk && !pending.IsDisposed)
					{
						pending.Close();
                        if(!pending.IsDisposed)exitAfterDay=false;
					}
				});
			}
			else if (!e.Cancel)
			{
				Form[] array = Desks.Where((Form d) => d.Text == "Настройки страницы").ToArray();
				foreach (Form form in array)
				{
					form.Close();
				}
				CloseDesks();
			}
		}

		private void MarkSeen(ClubMessage m)
		{
			if (Running14 || m == null || m.Seen || pages.SelectedTab != inbox || !base.Visible || refreshing)
			{
				return;
			}
            if(!Decision231.Local(game,Mail231(m,"read")).Ok)return;
            if(m.Sender=="Правление" && m.Subject=="План на сезон")RefreshTasks26();
			foreach (ListViewItem selectedItem in letters.SelectedItems)
			{
				if (selectedItem.Tag == m)
				{
					selectedItem.ForeColor = Color.Black;
					selectedItem.SubItems[3].Text = (string.IsNullOrEmpty(m.Resolution) ? "Прочитано" : "Отвечено");
				}
			}
			CountUnread();
			try
			{
				Saves.Write(game, activeSave);
			}
			catch (Exception ex)
			{
				reply.Text = "Ошибка записи отметки • " + ex.Message;
			}
		}

		private void CountUnread()
		{
			int num = game.Inbox.Count((ClubMessage m) => !m.Seen);
			InboxButton21(num);
            inbox.Text = ((num == 0) ? "Входящие клуба" : ("Входящие клуба (" + num + ")"));
		}
	}
}

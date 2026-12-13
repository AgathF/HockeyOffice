using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Windows.Media;

namespace HockeyOffice
{
	internal sealed class ArenaAudio : IMessageFilter
	{
		private const int EffectOffset = 6;

		private static readonly string[] Names = new string[6] { "click", "close", "sign", "goal", "shot", "whistle" };

		private static readonly Dictionary<string, MediaPlayer> opened = new Dictionary<string, MediaPlayer>();

		private static readonly string file = Path.Combine(Path.GetDirectoryName(Saves.FileFor(0)), "sound.cfg");

		private static readonly int[] settings = new int[12]
		{
			1, 1, 3, 3, 33, 45, 38, 43, 60, 55,
			26, 32
		};

		private static bool started;

		internal static bool Popups
		{
			get
			{
				return settings[1] == 1;
			}
		}

		private static bool Open(string name)
		{
			if (opened.ContainsKey(name))
			{
				return true;
			}
			string text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sound", name + ".mp3");
			if (!File.Exists(text))
			{
				return false;
			}
			MediaPlayer mediaPlayer = new MediaPlayer();
			mediaPlayer.Open(new Uri(text));
			opened.Add(name, mediaPlayer);
			return true;
		}

		public bool PreFilterMessage(ref Message m)
		{
			if (m.Msg == 514 || (m.Msg == 257 && (m.WParam.ToInt32() == 32 || m.WParam.ToInt32() == 13)))
			{
				ButtonBase buttonBase = Control.FromHandle(m.HWnd) as ButtonBase;
				if (buttonBase != null && buttonBase.Enabled)
				{
					Effect((buttonBase.Text.StartsWith("Закры") || buttonBase.Text.StartsWith("Отмен")) ? "close" : "click");
				}
			}
			if (m.Msg == 16 && Control.FromHandle(m.HWnd) is Form)
			{
				Effect("close");
			}
			return false;
		}

		internal static void Start()
		{
			try
			{
				if (File.Exists(file))
				{
					string[] array = File.ReadAllLines(file);
					for (int i = 0; i < Math.Min(settings.Length, array.Length); i++)
					{
						int result;
						if (int.TryParse(array[i], out result) && result >= 0 && result <= ((i < 2) ? 1 : ((i < 4) ? 3 : 100)) && (i < 2 || i > 3 || result > 0))
						{
							settings[i] = result;
						}
					}
				}
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
			started = true;
			Application.AddMessageFilter(new ArenaAudio());
			Application.ApplicationExit += delegate
			{
				foreach (MediaPlayer value in opened.Values)
				{
					value.Close();
				}
			};
			string[] names = Names;
			foreach (string name in names)
			{
				Open(name);
			}
		}

		internal static bool Audible(int speed)
		{
			if (settings[0] == 1)
			{
				return speed < 25;
			}
			return false;
		}

		internal static void StopRink()
		{
			string[] array = new string[3] { "goal", "shot", "whistle" };
			foreach (string key in array)
			{
				if (opened.ContainsKey(key))
				{
					opened[key].Stop();
				}
			}
		}

		internal static void Effect(string name, int speed = 1)
		{
			if (!started || !Audible(speed))
			{
				return;
			}
			int num = Array.IndexOf(Names, name);
			if (num >= 0)
			{
				int num2 = settings[6 + num];
				if (num2 != 0 && Open(name))
				{
					MediaPlayer mediaPlayer = opened[name];
					mediaPlayer.Volume = (double)num2 / 100.0;
					mediaPlayer.Position = TimeSpan.Zero;
					mediaPlayer.Play();
				}
			}
		}

		internal static void Configure(Form parent)
		{
			Form form = new Form();
			form.Text = "Звук и голы";
			form.ClientSize = new Size(460, 408);
			form.Font = parent.Font;
			form.StartPosition = FormStartPosition.CenterParent;
			Form form2 = form;
			CheckBox master = new CheckBox
			{
				Left = 18,
				Top = 15,
				AutoSize = true,
				Text = "Включить звук",
				Checked = (settings[0] > 0)
			};
			CheckBox goals = new CheckBox
			{
				Left = 18,
				Top = 48,
				AutoSize = true,
				Text = "Выездное уведомление и пауза после гола",
				Checked = Popups
			};
			master.CheckedChanged += delegate
			{
				settings[0] = (master.Checked ? 1 : 0);
				if (!master.Checked)
				{
					foreach (MediaPlayer value in opened.Values)
					{
						value.Stop();
					}
				}
			};
			goals.CheckedChanged += delegate
			{
				settings[1] = (goals.Checked ? 1 : 0);
			};
			form2.Controls.Add(master);
			form2.Controls.Add(goals);
			string[] array = new string[6] { "Нажатие", "Закрытие", "Подписание", "Гол", "Бросок", "Свисток" };
			for (int num = 0; num < Names.Length; num++)
			{
				int j = num;
				int top = 86 + num * 45;
				form2.Controls.Add(new Label
				{
					Left = 18,
					Top = top,
					Width = 118,
					Text = array[j]
				});
				TrackBar level = new TrackBar
				{
					Left = 141,
					Top = top,
					Width = 210,
					Height = 32,
					Maximum = 100,
					TickFrequency = 20,
					Value = settings[6 + j]
				};
				level.ValueChanged += delegate
				{
					settings[6 + j] = level.Value;
				};
				form2.Controls.Add(level);
				Button button = new Button();
				button.Left = 365;
				button.Top = top;
				button.Text = "Тест";
				button.Width = 75;
				button.Height = 30;
				Button button2 = button;
				button2.Click += delegate
				{
					Effect(Names[j]);
				};
				form2.Controls.Add(button2);
			}
			form2.Controls.Add(new Label
			{
				Left = 18,
				Top = 355,
				Width = 422,
				Height = 48,
				Text = "Ноль выключает канал. На скорости ×25 и выше звуки событий на льду отключаются."
			});
			form2.FormClosed += delegate
			{
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(file));
					File.WriteAllLines(file, Array.ConvertAll(settings, (int x) => x.ToString()));
				}
				catch (Exception ex)
				{
					MessageBox.Show(parent, "Не удалось сохранить звук. " + ex.Message);
				}
			};
			Office office = parent as Office;
			if (office != null)
			{
				office.ShowDesk(form2);
			}
			else
			{
				form2.Show(parent);
			}
		}
	}
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace spojovacka
{
    public partial class MainWindow : Window
    {
        private List<CvicnaSada> _vychoziSady;
        private CvicnaSada _aktualniSada;
        private List<PolozkaPrizrazeni> _levePolozky = new List<PolozkaPrizrazeni>();
        private List<PolozkaPrizrazeni> _pravePolozky = new List<PolozkaPrizrazeni>();
        
        private PolozkaPrizrazeni _vybranaPolozka = null;
        private List<Spojeni> _seznamSpojeni = new List<Spojeni>();
        private Random _nahoda = new Random();

        public MainWindow()
        {
            InitializeComponent();
            NacistVychoziSady();
        }

        private void NacistVychoziSady()
        {
            _vychoziSady = new List<CvicnaSada>
            {
                new CvicnaSada("Hardware", new Dictionary<string, string> {
                    { "CPU", "Mozek počítače" }, { "RAM", "Volatilní paměť" }, 
                    { "GPU", "Vykreslování grafiky" }, { "HDD", "Magnetické úložiště" }, { "PSU", "Zdroj napájení" }
                }),
                new CvicnaSada("Programování", new Dictionary<string, string> {
                    { "C#", "OOP jazyk od Microsoftu" }, { "Python", "Významné odsazování" }, 
                    { "SQL", "Dotazování databází" }, { "HTML", "Webové značkování" }, { "Git", "Správa verzí" }
                }),
                new CvicnaSada("Sítě", new Dictionary<string, string> {
                    { "Router", "Směruje síťový provoz" }, { "Switch", "Propojuje zařízení v LAN" }, 
                    { "DNS", "Překládá doménová jména" }, { "IP", "Síťová adresa" }
                })
            };

            KombiSady.ItemsSource = _vychoziSady;
            KombiSady.SelectedIndex = 0;
        }

        private void KombiSady_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (KombiSady.SelectedItem is CvicnaSada sada)
            {
                _aktualniSada = sada;
                InicializovatCviceni();
            }
        }

        private void Vygenerovat_Click(object sender, RoutedEventArgs e)
        {
            InicializovatCviceni();
        }

        private void InicializovatCviceni()
        {
            TextSkore.Text = "";
            _vybranaPolozka = null;
            _seznamSpojeni.Clear();
            KresliciPlatno.Children.Clear();

            _levePolozky.Clear();
            _pravePolozky.Clear();

            var leveKlice = _aktualniSada.Pary.Keys.OrderBy(x => _nahoda.Next()).ToList();
            var praveHodnoty = _aktualniSada.Pary.Values.OrderBy(x => _nahoda.Next()).ToList();

            foreach (var klic in leveKlice) _levePolozky.Add(new PolozkaPrizrazeni(klic, true, klic));
            foreach (var hodnota in praveHodnoty) _pravePolozky.Add(new PolozkaPrizrazeni(hodnota, false, _aktualniSada.Pary.FirstOrDefault(x => x.Value == hodnota).Key));

            LevePolozkyControl.ItemsSource = null;
            PravePolozkyControl.ItemsSource = null;
            LevePolozkyControl.ItemsSource = _levePolozky;
            PravePolozkyControl.ItemsSource = _pravePolozky;
        }

        private void Polozka_Click(object sender, RoutedEventArgs e)
        {
            if (TextSkore.Text != "") return;
            
            var kliknutaPolozka = (PolozkaPrizrazeni)((Button)sender).Tag;

            var existujiciSpojeni = _seznamSpojeni.FirstOrDefault(c => c.Leva == kliknutaPolozka || c.Prava == kliknutaPolozka);
            if (existujiciSpojeni != null)
            {
                KresliciPlatno.Children.Remove(existujiciSpojeni.Cara);
                _seznamSpojeni.Remove(existujiciSpojeni);
                existujiciSpojeni.Leva.NastavitStav(StavPolozky.Vychozi);
                existujiciSpojeni.Prava.NastavitStav(StavPolozky.Vychozi);
                if (_vybranaPolozka == kliknutaPolozka) _vybranaPolozka = null;
                return;
            }

            if (_vybranaPolozka == null)
            {
                _vybranaPolozka = kliknutaPolozka;
                _vybranaPolozka.NastavitStav(StavPolozky.Vybrana);
            }
            else
            {
                if (_vybranaPolozka.JeLeva == kliknutaPolozka.JeLeva)
                {
                    _vybranaPolozka.NastavitStav(StavPolozky.Vychozi);
                    _vybranaPolozka = kliknutaPolozka;
                    _vybranaPolozka.NastavitStav(StavPolozky.Vybrana);
                }
                else
                {
                    var leva = _vybranaPolozka.JeLeva ? _vybranaPolozka : kliknutaPolozka;
                    var prava = _vybranaPolozka.JeLeva ? kliknutaPolozka : _vybranaPolozka;

                    leva.NastavitStav(StavPolozky.Spojena);
                    prava.NastavitStav(StavPolozky.Spojena);

                    var cara = new Line { Stroke = (SolidColorBrush)new BrushConverter().ConvertFrom("#9CA3AF"), StrokeThickness = 3 };
                    _seznamSpojeni.Add(new Spojeni { Leva = leva, Prava = prava, Cara = cara });
                    KresliciPlatno.Children.Add(cara);

                    _vybranaPolozka = null;
                    AktualizovatCary();
                }
            }
        }

        private void AktualizovatCary()
        {
            foreach (var spojeni in _seznamSpojeni)
            {
                var leveTlacitko = NajitTlacitko(LevePolozkyControl, spojeni.Leva);
                var praveTlacitko = NajitTlacitko(PravePolozkyControl, spojeni.Prava);

                if (leveTlacitko != null && praveTlacitko != null)
                {
                    Point p1 = leveTlacitko.TransformToAncestor(HerniPlocha).Transform(new Point(leveTlacitko.ActualWidth, leveTlacitko.ActualHeight / 2));
                    Point p2 = praveTlacitko.TransformToAncestor(HerniPlocha).Transform(new Point(0, praveTlacitko.ActualHeight / 2));

                    spojeni.Cara.X1 = p1.X; spojeni.Cara.Y1 = p1.Y;
                    spojeni.Cara.X2 = p2.X; spojeni.Cara.Y2 = p2.Y;
                }
            }
        }

        private Button NajitTlacitko(ItemsControl control, PolozkaPrizrazeni polozka)
        {
            var kontejner = control.ItemContainerGenerator.ContainerFromItem(polozka) as FrameworkElement;
            if (kontejner != null)
                return VisualTreeHelper.GetChild(kontejner, 0) as Button;
            return null;
        }

        private void HerniPlocha_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            AktualizovatCary();
        }

        private void Odevzdat_Click(object sender, RoutedEventArgs e)
        {
            if (_levePolozky.Count == 0) return;

            int spravne = 0;
            foreach (var spojeni in _seznamSpojeni)
            {
                if (spojeni.Leva.IdShody == spojeni.Prava.IdShody)
                {
                    spravne++;
                    spojeni.Cara.Stroke = (SolidColorBrush)new BrushConverter().ConvertFrom("#10B981");
                }
                else
                {
                    spojeni.Cara.Stroke = (SolidColorBrush)new BrushConverter().ConvertFrom("#EF4444");
                }
            }

            TextSkore.Text = $"Skóre: {spravne} / {_levePolozky.Count}";
            _vybranaPolozka?.NastavitStav(StavPolozky.Vychozi);
            _vybranaPolozka = null;
        }

        private void NacistCsv_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog { Filter = "CSV Soubory (*.csv)|*.csv|Všechny soubory (*.*)|*.*" };
            if (ofd.ShowDialog() == true)
            {
                try
                {
                    var radky = File.ReadAllLines(ofd.FileName);
                    var slovnik = new Dictionary<string, string>();
                    foreach (var radek in radky)
                    {
                        if (string.IsNullOrWhiteSpace(radek)) continue;
                        var casti = radek.Split(';');
                        if (casti.Length >= 2)
                        {
                            string klic = casti[0].Trim(' ', '"');
                            string hodnota = casti[1].Trim(' ', '"');
                            if (!slovnik.ContainsKey(klic)) slovnik.Add(klic, hodnota);
                        }
                    }

                    if (slovnik.Count < 3 || slovnik.Count > 10)
                    {
                        MessageBox.Show("CSV musí obsahovat mezi 3 a 10 platnými páry.");
                        return;
                    }

                    var novaSada = new CvicnaSada(System.IO.Path.GetFileNameWithoutExtension(ofd.FileName), slovnik);
                    _vychoziSady.Add(novaSada);
                    KombiSady.ItemsSource = null;
                    KombiSady.ItemsSource = _vychoziSady;
                    KombiSady.SelectedItem = novaSada;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Chyba při čtení CSV: {ex.Message}");
                }
            }
        }
    }

    public class CvicnaSada
    {
        public string Nazev { get; set; }
        public Dictionary<string, string> Pary { get; set; }
        public CvicnaSada(string nazev, Dictionary<string, string> pary)
        {
            Nazev = nazev;
            Pary = pary;
        }
    }

    public class Spojeni
    {
        public PolozkaPrizrazeni Leva { get; set; }
        public PolozkaPrizrazeni Prava { get; set; }
        public Line Cara { get; set; }
    }

    public enum StavPolozky { Vychozi, Vybrana, Spojena }
    public class PolozkaPrizrazeni : INotifyPropertyChanged
    {
        public string Text { get; set; }
        public bool JeLeva { get; set; }
        public string IdShody { get; set; }
        
        private SolidColorBrush _barva = (SolidColorBrush)new BrushConverter().ConvertFrom("#FFFFFF");
        public SolidColorBrush Barva
        {
            get => _barva;
            set { _barva = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Barva")); }
        }

        public PolozkaPrizrazeni(string text, bool jeLeva, string idShody)
        {
            Text = text;
            JeLeva = jeLeva;
            IdShody = idShody;
        }

        public void NastavitStav(StavPolozky stav)
        {
            var konvertor = new BrushConverter();
            Barva = stav switch
            {
                StavPolozky.Vybrana => (SolidColorBrush)konvertor.ConvertFrom("#FDE047"),
                StavPolozky.Spojena => (SolidColorBrush)konvertor.ConvertFrom("#93C5FD"),
                _ => (SolidColorBrush)konvertor.ConvertFrom("#FFFFFF")
            };
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
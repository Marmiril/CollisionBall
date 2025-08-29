using Collision.Core;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D; 
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Linq;
using System.Media;
using IOPath = System.IO.Path;

namespace Collision
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        // Booleano para comprobar si se está arrastrando la bola en el cavas.
        bool _arrastrando = false;

        // Posición del ratón cuando pulsaste sobre la bola (en coordinadas del canvas).
        Vec2 _ratonInicio;

        // Posición de la bola cuando se pulsó en ella.
        Vec2 _bolaInicio;

        // Guardo la posición inicial de la bola para reaparición
        Vec2 _posicionInicial;

        // Campo del contador.
        int _aciertos = 0;

        // Nº de vidas
        int _vidas = 3;
        bool _gameOver = false;

        // Sonidos.       
        private System.Media.SoundPlayer _sndHit;
        private System.Media.SoundPlayer _sndCoin;
        private System.Media.SoundPlayer _sndGameOver;
        private System.Media.SoundPlayer _sndvictory;

        // Candado para que no se resten más vidas a la hora de chocar, MouseMove se dispara muchas veces y resta muchas vidas con un tan solo choque.
        bool _colisionando = false;

        // Temporizador del juego a 3min.
        int _tiempoRestante = 180;
        System.Windows.Threading.DispatcherTimer _timer;



        public MainWindow()
        {
            InitializeComponent();
            
            var baseDir = AppDomain.CurrentDomain.BaseDirectory; // Hace referencia la carpeta de .exe
            _sndHit = new SoundPlayer(IOPath.Combine(baseDir, "Sounds", "choque.wav"));
            _sndCoin = new SoundPlayer(IOPath.Combine(baseDir,"Sounds", "acierto.wav"));
            _sndGameOver = new SoundPlayer(IOPath.Combine(baseDir,"Sounds", "gameOver.wav"));
            _sndvictory = new SoundPlayer(IOPath.Combine(baseDir, "Sounds", "victoria.wav"));
            /*
            _sndHit.Load();
            _sndCoin.Load();
            _sndGameOver.Load();
            */


            var pHit = _sndHit.SoundLocation;
            var pCoin = _sndCoin.SoundLocation;
            var pOver = _sndGameOver.SoundLocation;

            if (!System.IO.File.Exists(pHit) || !System.IO.File.Exists(pCoin) || !System.IO.File.Exists(pOver))
            {
                MessageBox.Show(
                    "Falta algún .wav.\n\nBuscados en:\n" +
                    "${pHit}\n{pCoin}\n{pOver}\n\n" +
                    "Comprueba que la carpeta 'Sounds' está junto al .exe y que las propiedades son:" +
                    "Acción de compliación: Content(Contenido)\n" +
                    "Copiar en Salida: Copy if newer (Copiar si posterior)."
                    );
                return; // Salida para no crashear.
            }

            // Cargar en memoria (sin reproducir nada).
            try
            {
                _sndHit.Load();
                _sndCoin.Load();    
                _sndGameOver.Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando sonidos: " + ex.Message);
                return;
            }

            // Cuando la ventana termina de dibujarse colocamos la bola.
            Loaded += (_, __) =>
            {
                // Posición inicial en píxeles.
                Canvas.SetLeft(Bola, 20);
                Canvas.SetTop(Bola, 20);

                Canvas.SetLeft(Casilla, 600);
                Canvas.SetTop(Casilla, 400);

                _posicionInicial = new Vec2(20, 20);
                Canvas.SetLeft(Bola, _posicionInicial.X);
                Canvas.SetTop(Bola, _posicionInicial.Y);
            };            

            Bola.MouseDown += Bola_MouseDown;
            Bola.MouseMove += Bola_MouseMove;
            Bola.MouseUp += Bola_MouseUp;

            SetEstado("Arrastra la bolita hasta la casilla");
            ActualizarAciertosUI();
            ActualizarVidasUI();

            _timer = new System.Windows.Threading.DispatcherTimer(); 
            _timer.Interval = TimeSpan.FromSeconds(1); // Se le indica que se dispare cada segundo.
            _timer.Tick += Timer_Tick;
            _timer.Start();
            ActualizarTiempoUI();
        }

        private void Bola_MouseDown(object sender, MouseButtonEventArgs e)
        {
            _arrastrando = true;

            // Posición del ratón en coordenadas del canvas.
            var p = e.GetPosition(Lienzo);
            _ratonInicio = new Vec2(p.X, p.Y);

            // Posición actual de la bola. Si es NaN se trata como 0.
            double x = double.IsNaN(Canvas.GetLeft(Bola)) ? 0 : Canvas.GetLeft(Bola);
            double y = double.IsNaN(Canvas.GetTop(Bola)) ? 0 : Canvas.GetTop(Bola);

            // Guarda la foto de la bola.
            _bolaInicio = new Vec2(x, y);

            Bola.CaptureMouse();
        }

        private void Bola_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_arrastrando) return; // Si no se está moviendo el ratón no acontece nada.

            if (_gameOver) return;

            // Posición actual del ratón en el canvas.
            var p = e.GetPosition(Lienzo);
            var ratonActual = new Vec2(p.X, p.Y);

            // Desplazamiento actual.
            // ratonActual - _ratonInicio = cuánto se movió el ratón desde que empezaste a arrastrar.
            var delta = ratonActual - _ratonInicio;

            // Nueva posición tentativa de la bola, donde estaba antes + desplazamiento.
            //_bolaInicio + delta = aplicamos ese desplazamiento a la bola.
            var nuevaPos = _bolaInicio + delta;

            // CLAMP: limitar para que no se salga del canvas.
            double maxX = Lienzo.ActualWidth -   Bola.Width;
            double maxY = Lienzo.ActualHeight - Bola.Height;

            double clampedX = Math.Max(0, Math.Min(nuevaPos.X, maxX));
            double clampedY = Math.Max(0, Math.Min(nuevaPos.Y, maxY));

            clampedX = Math.Round(clampedX);
            clampedY = Math.Round(clampedY);

            //Canvas.SetLeft / Top = actualizamos la posición visual de la bola.
            Canvas.SetLeft(Bola, clampedX);
            Canvas.SetTop (Bola, clampedY);

 
            if (ChocaConMuro())
            {   
                if (!_colisionando)
                {
                    _colisionando = true;
                    SetEstado("Has chocado.");
                    _sndHit?.Play();
                    PerderVida();
                    Bola.ReleaseMouseCapture();
                    Canvas.SetLeft(Bola, _posicionInicial.X);
                    Canvas.SetTop(Bola, _posicionInicial.Y);
                    _arrastrando = false;

                   // _bolaInicio = _posicionInicial;
                   // _ratonInicio = ratonActual;
                    return;
                }
            }
            else
            {
                if (_colisionando)
                {
                    _colisionando = false;
                    SetEstado("Mueve la bolita hasta la casilla.");
                }

            }
        }

        private void Bola_MouseUp(object sender, MouseButtonEventArgs e)
        {
            _arrastrando = false;

            // Ya no se captura el movimiento del ratón de manera que no se necesita recibir más eventos.
            Bola.ReleaseMouseCapture();

            // Comprobamos si se encuentra dentro de la casilla.
            if (BolaEntraDentroDeCasilla())
            {

                _aciertos++;
                ActualizarAciertosUI();
                SetEstado("Ole!!");
                _sndCoin?.Play();
                //MessageBox.Show("Has llegado a la casilla.");.

               
                // Centrar la bola en caso de que esté dentro de casilla.
                double cx = Canvas.GetLeft(Casilla) + Casilla.Width / 2;
                double cy = Canvas.GetTop(Casilla) + Casilla.Height / 2;
                Canvas.SetLeft(Bola, cx - Bola.Width / 2);
                Canvas.SetTop(Bola, cy - Bola.Height / 2);

                // Temporizador para centrar en casilla.
                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromMilliseconds(600);

                timer.Tick += (s, args) =>
                {
                    timer.Stop();

                    // Volver a la posición inicial.
                    Canvas.SetLeft(Bola, _posicionInicial.X);
                    Canvas.SetTop(Bola, _posicionInicial.Y);

                    if (LblVictoria.Visibility != Visibility.Visible)
                    {
                        // Volver al mensaje base.
                        SetEstado("Arrastra la bolita hasta la casilla."); 
                    }

                };
                timer.Start();

                MostrarSiguienteMuro();
            }
        }

        private bool BolaEntraDentroDeCasilla()
        {
            // Devolverá true si la bola está dentro de la casilla.
            double bx = Canvas.GetLeft(Bola);
            double by = Canvas.GetTop(Bola);

            double rx = Canvas.GetLeft(Casilla);
            double ry = Canvas.GetTop(Casilla);

            return bx >= rx && by >= ry &&
                   bx + Bola.Width <= rx + Casilla.Width &&
                   by + Bola.Height <= ry + Casilla.Height;
        }

        private void ActualizarAciertosUI()
        {
            LblAciertos.Text = $"Aciertos: {_aciertos}";
        }

        private void SetEstado(string mensaje)
        {
            LblEstado.Text = mensaje;    
        }

        // Función para obtener el rectángulo de un elemento.
        private Rect Bounds(FrameworkElement el)
        {
            double x = Canvas.GetLeft(el);
            double y = Canvas.GetTop(el);
            return new Rect(x, y, el.Width, el.Height);
        }

        // Función para comprobar que se choca la bola con el muro.
        private bool ChocaConMuro()
        {

            var rb = Bounds(Bola);

            // Aquí se recorren todos lo hijos de canvas que tengan el tag "muro".
            foreach (var rect in Lienzo.Children.OfType<Rectangle>())
            {
                if((rect.Tag as string) == "Muro" && rect.Visibility == Visibility.Visible)
                {
                    if (rb.IntersectsWith(Bounds(rect)))
                    {
                        return true;
                    }
                }
            }   
            return false;
        }

        // Función para actualizar el nº de vidas.
        private void ActualizarVidasUI()
        {
            LblVidas.Text = $"Vidas: {_vidas}"; 
        }

        // Función para perder vida.
        private void PerderVida()
        {
            if (_vidas > 0)
            {
                _vidas--;
                ActualizarVidasUI();
                
                if (_vidas == 0)
                {
                    GameOver();
                    Bola.IsEnabled = false;
                }
            }       
        }   

        private void GameOver()
        {
            if (_gameOver) return;
            _timer.Stop(); // Se para el tiempo para que no se solapen los gameover de perder vida con el de tiempo.
            _gameOver = true;
            SetEstado("Game Over");
            _sndGameOver?.Play();

            BtnRestart.Visibility = Visibility.Visible;
        }

        // Función para mostrar muros en base a aciertos.
        private void MostrarSiguienteMuro()
        {
            bool hayMuro = false;

            // Aquí la función busca el primer Muro.collapsed
            foreach(var rect in Lienzo.Children.OfType<Rectangle>())
            {
                if ((rect.Tag as string) == "Muro" && rect.Visibility == Visibility.Collapsed)
                {                    
                    rect.Visibility = Visibility.Visible;
                    hayMuro = true;
                    break; // Sale en cuento encuentra uno.
                }
            }
            if (!hayMuro)
            {
                Victoria();
            }
        }

        // Botón de reinicio
        private void BtnRestart_Click(object sender, RoutedEventArgs e)
        {
            ReiniciarPartida();
        }

        // Función para reiniciar partida.
        private void ReiniciarPartida()
        {
            // Estado básico.
            _gameOver = false;
            _arrastrando = false;

            // Se reinician contadores.
            _vidas = 3;
            _aciertos = 0;

            ActualizarAciertosUI();
            ActualizarVidasUI();

            // Se reinicia el mensaje.
            SetEstado("Arrastra la bolita hasta la casilla."); ;

            // Ocultar el botón de reinciar.
            BtnRestart.Visibility = Visibility.Collapsed;

            // Activar la interacción con la bola tras el gameover
            Bola.IsEnabled = true;

            // Reposicionar la bola a la posición inicial.
            Canvas.SetLeft(Bola, _posicionInicial.X);
            Canvas.SetTop(Bola, _posicionInicial.Y);
            _bolaInicio = _posicionInicial;

            // Colapsar los muros.
            foreach(var rect in Lienzo.Children.OfType<Rectangle>())
            {
                if ((rect.Tag as string) == "Muro")
                {
                    rect.Visibility = Visibility.Collapsed;
                }   
            }

            // Ocultar mensaje de victoria
            LblVictoria.Visibility = Visibility.Collapsed;

            // Se resetea el tiempo.
            _tiempoRestante = 180;
            ActualizarTiempoUI();
            _timer.Start();
        }

        // Función de haber pasado el juego.
        private void Victoria()
        {
            SetEstado("Has conseguido terminar este pedazo de juego. ¡Enhorabuena!");
            _sndvictory?.Play();
            Bola.IsEnabled = true;
            BtnRestart.Visibility = Visibility.Visible;
            LblVictoria.Visibility = Visibility.Visible;
            LblVictoria.Text = "Victoria ¡Enhorabuena!";
            _timer.Stop();
        }

        // Función para actualizar el tiempo
        private void ActualizarTiempoUI()
        {
            int minutos = _tiempoRestante / 60;
            int segundos = _tiempoRestante % 60;
            LblTiempo.Text = $"{minutos:00}:{segundos:00}";
        }

        // Función del Tick
        private void Timer_Tick (object sender, EventArgs e)
        {
            _tiempoRestante--;
            ActualizarTiempoUI();

            if (_tiempoRestante == 0)
            {
                LblEstado.Text = "Se acabó el tiempo";
                GameOver();
                _timer.Stop();
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Sistema_Gestión_Biblioteca_UCE
{
    // ========== EXCEPCIONES PERSONALIZADAS ==========
    public class LibroNoDisponibleException : Exception
    {
        public LibroNoDisponibleException(string message) : base(message) { }
    }

    public class LibroNoEncontradoException : Exception
    {
        public LibroNoEncontradoException(string message) : base(message) { }
    }

    public class UsuarioSuspendidoException : Exception
    {
        public UsuarioSuspendidoException(string message) : base(message) { }
    }

    // ========== CLASE LIBRO CON VALIDACIONES ==========
    public class Libro
    {
        // Campos privados para encapsulación
        private string _isbn = string.Empty;
        private string _titulo = string.Empty;
        private string _autor = string.Empty;
        private int _anio;
        private bool _disponible = true;

        // Propiedades con validación
        public string ISBN
        {
            get => _isbn;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException(" ISBN no puede estar vacío");
                _isbn = value;
            }
        }

        public string Titulo
        {
            get => _titulo;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException(" Título no puede estar vacío");
                _titulo = value;
            }
        }

        public string Autor
        {
            get => _autor;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException(" Autor no puede estar vacío");
                _autor = value;
            }
        }

        public int Anio
        {
            get => _anio;
            set
            {
                if (value < 1000 || value > DateTime.Now.Year)
                    throw new ArgumentException($" Año debe estar entre 1000 y {DateTime.Now.Year}");
                _anio = value;
            }
        }

        public string Categoria { get; set; }
        public string Editorial { get; set; }
        public int Paginas { get; set; }

        // Propiedad con acceso controlado
        public bool Disponible
        {
            get => _disponible;
            private set => _disponible = value;
        }

        public Libro(string isbn, string titulo, string autor, int anio, string categoria, string editorial, int paginas)
        {
            ISBN = isbn;
            Titulo = titulo;
            Autor = autor;
            Anio = anio;
            Categoria = categoria;
            Editorial = editorial;
            Paginas = paginas;
        }

        public bool Prestar()
        {
            if (!Disponible)
                throw new LibroNoDisponibleException($"El libro '{Titulo}' no está disponible");

            Disponible = false;
            return true;
        }

        public bool Devolver()
        {
            Disponible = true;
            return true;
        }

        public override string ToString()
        {
            string estado = Disponible ? " DISPONIBLE" : " PRESTADO";
            return $"📖 {Titulo} - {Autor} ({Anio}) | {Categoria} | {Editorial} | {Paginas} págs | {estado} | ISBN: {ISBN}";
        }
    }

    // ========== CLASE PRÉSTAMO ==========
    public class Prestamo
    {
        public string Usuario { get; set; }
        public Libro Libro { get; set; }
        public DateTime FechaPrestamo { get; set; }
        public DateTime FechaDevolucion { get; set; }

        public Prestamo(string usuario, Libro libro)
        {
            Usuario = usuario;
            Libro = libro;
            FechaPrestamo = DateTime.Now;
            FechaDevolucion = DateTime.Now.AddDays(14); // 2 semanas
        }

        public bool EstaVencido() => DateTime.Now > FechaDevolucion;

        public override string ToString()
        {
            string estado = EstaVencido() ? " VENCIDO" : " EN PLAZO";
            return $" {Usuario} |  {Libro.Titulo} | Préstamo: {FechaPrestamo:dd/MM/yyyy} | Vence: {FechaDevolucion:dd/MM/yyyy} | {estado}";
        }
    }

    // ========== CLASE BIBLIOTECA ==========
    public class Biblioteca
    {
        // Colecciones requeridas
        private List<Libro> _libros;  // List<Libro> para inventario
        private Dictionary<string, List<Prestamo>> _prestamosPorUsuario;  // Dictionary para préstamos
        private List<string> _usuariosSuspendidos;
        private CancellationTokenSource _cancellationTokenSource;

        public Biblioteca()
            : this(new List<Libro>(), new Dictionary<string, List<Prestamo>>(), new List<string>(), new CancellationTokenSource())
        {
            CargarLibrosPrueba();
        }

        // Constructor principal sugerido por IDE0290
        public Biblioteca(List<Libro> libros, Dictionary<string, List<Prestamo>> prestamosPorUsuario, List<string> usuariosSuspendidos, CancellationTokenSource cancellationTokenSource)
        {
            _libros = libros;
            _prestamosPorUsuario = prestamosPorUsuario;
            _usuariosSuspendidos = usuariosSuspendidos;
            _cancellationTokenSource = cancellationTokenSource;
        }

        private void CargarLibrosPrueba()
        {
            // 12 LIBROS DE DIFERENTES CATEGORÍAS (mínimo 10)
            _libros.AddRange(new[]
            {
                new Libro("978-8437604947", "Cien años de soledad", "Gabriel García Márquez", 1967, "Realismo Mágico", "Sudamericana", 471),
                new Libro("978-8497593278", "1984", "George Orwell", 1949, "Ciencia Ficción", "Debolsillo", 326),
                new Libro("978-8420674769", "Don Quijote de la Mancha", "Miguel de Cervantes", 1605, "Clásico", "Alfaguara", 1345),
                new Libro("978-8498381412", "El nombre del viento", "Patrick Rothfuss", 2007, "Fantasía", "Plaza & Janés", 882),
                new Libro("978-8408119372", "Harry Potter y la piedra filosofal", "J.K. Rowling", 1997, "Fantasía", "Salamandra", 309),
                new Libro("978-8408052991", "Los pilares de la Tierra", "Ken Follett", 1989, "Histórica", "Plaza & Janés", 1104),
                new Libro("978-8408055749", "Juego de tronos", "George R.R. Martin", 1996, "Fantasía", "Gigamesh", 694),
                new Libro("978-8408054247", "El código Da Vinci", "Dan Brown", 2003, "Thriller", "Umbriel", 656),
                new Libro("978-8408056449", "La chica del tren", "Paula Hawkins", 2015, "Thriller", "Planeta", 466),
                new Libro("978-8408057897", "Sapiens", "Yuval Noah Harari", 2014, "Ensayo", "Debate", 496),
                new Libro("978-8466338091", "El alquimista", "Paulo Coelho", 1988, "Novela", "Planeta", 208),
                new Libro("978-8420465945", "La sombra del viento", "Carlos Ruiz Zafón", 2001, "Misterio", "Planeta", 576)
            });
        }

        // ========== MÉTODOS ASÍNCRONOS (Multihilos y async/await) ==========

        // Task.Delay() simulando búsqueda en base de datos
        public async Task<List<Libro>> BuscarLibrosAsync(string criterio, CancellationToken cancellationToken = default)
        {
            Console.WriteLine("\n Iniciando búsqueda asíncrona...");
            Console.WriteLine("   (Presiona 'c' para cancelar)");

            // SIMULAR BÚSQUEDA EN BASE DE DATOS
            await Task.Delay(2000, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            // LINQ CON LAMBDAS PARA FILTRAR (requerimiento)
            return _libros
                .Where(libro => libro.Titulo.Contains(criterio, StringComparison.OrdinalIgnoreCase) ||
                               libro.Autor.Contains(criterio, StringComparison.OrdinalIgnoreCase) ||
                               libro.Categoria.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Múltiples búsquedas simultáneas usando Task.Run()
        public async Task<List<List<Libro>>> BuscarMultiplesCriteriosAsync(List<string> criterios)
        {
            Console.WriteLine($"\n Ejecutando {criterios.Count} búsquedas simultáneas...");

            var tasks = criterios.Select(criterio =>
                Task.Run(() => BuscarLibrosAsync(criterio))).ToArray();

            var resultados = await Task.WhenAll(tasks);
            return resultados.ToList();
        }

        public void PrestarLibro(string usuario, string isbn)
        {
            // Verificar si usuario está suspendido
            if (_usuariosSuspendidos.Contains(usuario))
                throw new UsuarioSuspendidoException($"El usuario '{usuario}' está suspendido");

            // Buscar libro por ISBN
            var libro = _libros.FirstOrDefault(l => l.ISBN == isbn);
            if (libro == null)
                throw new LibroNoEncontradoException($"Libro con ISBN '{isbn}' no encontrado");

            // Intentar prestar
            if (libro.Prestar())
            {
                var prestamo = new Prestamo(usuario, libro);

                // Agregar al diccionario de préstamos
                if (!_prestamosPorUsuario.ContainsKey(usuario))
                    _prestamosPorUsuario[usuario] = new List<Prestamo>();

                _prestamosPorUsuario[usuario].Add(prestamo);
                Console.WriteLine($"\n PRÉSTAMO EXITOSO: '{libro.Titulo}' prestado a {usuario}");
            }
        }

        public void DevolverLibro(string usuario, string isbn)
        {
            var libro = _libros.FirstOrDefault(l => l.ISBN == isbn);
            if (libro == null)
                throw new LibroNoEncontradoException($"Libro con ISBN '{isbn}' no encontrado");

            if (libro.Devolver())
            {
                var prestamo = _prestamosPorUsuario[usuario]?
                    .FirstOrDefault(p => p.Libro.ISBN == isbn);

                if (prestamo != null)
                {
                    _prestamosPorUsuario[usuario].Remove(prestamo);

                    // Verificar si está vencido
                    if (prestamo.EstaVencido())
                    {
                        SuspenderUsuario(usuario);
                        Console.WriteLine($"\n ¡ATENCIÓN! Devolución tardía. Usuario '{usuario}' SUSPENDIDO.");
                    }
                }
                Console.WriteLine($"\n DEVOLUCIÓN EXITOSA: '{libro.Titulo}' devuelto");
            }
        }

        public List<Prestamo> ObtenerPrestamosUsuario(string usuario)
        {
            return _prestamosPorUsuario.ContainsKey(usuario) ?
                _prestamosPorUsuario[usuario] : new List<Prestamo>();
        }

        public List<Libro> ObtenerTodosLosLibros()
        {
            return _libros;
        }

        public void SuspenderUsuario(string usuario)
        {
            if (!_usuariosSuspendidos.Contains(usuario))
            {
                _usuariosSuspendidos.Add(usuario);
                Console.WriteLine($"\n Usuario '{usuario}' ha sido suspendido");
            }
        }

        public void MostrarEstadisticas()
        {
            int total = _libros.Count;
            int disponibles = _libros.Count(l => l.Disponible);
            int prestados = total - disponibles;
            int usuariosConPrestamos = _prestamosPorUsuario.Count;

            Console.WriteLine("\n════════════════  ESTADÍSTICAS  ════════════════");
            Console.WriteLine($" Total de libros: {total}");
            Console.WriteLine($" Disponibles: {disponibles}");
            Console.WriteLine($" Prestados: {prestados}");
            Console.WriteLine($" Usuarios con préstamos: {usuariosConPrestamos}");
            Console.WriteLine($" Usuarios suspendidos: {_usuariosSuspendidos.Count}");
            Console.WriteLine("══════════════════════════════════════════════");
        }

        public void CancelarBusqueda()
        {
            _cancellationTokenSource?.Cancel();
        }
    }

    // ========== PROGRAMA PRINCIPAL ==========
    class Program
    {
        private static Biblioteca biblioteca = new Biblioteca();
        private static CancellationTokenSource cts = new CancellationTokenSource();
        private static bool busquedaEnCurso = false;

        static async Task Main(string[] args)
        {
            Console.Title = " BIBLIOTECA UCE - Sistema de Gestión de Libros";
            Console.ForegroundColor = ConsoleColor.Cyan;

            MostrarEncabezado();

            bool salir = false;

            while (!salir)
            {
                MostrarMenu();
                Console.Write("\n Seleccione una opción (1-6): ");

                // Detectar tecla 'c' para cancelar búsqueda
                if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.C && busquedaEnCurso)
                {
                    CancelarBusqueda();
                    continue;
                }

                string? opcion = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(opcion))
                {
                    Console.WriteLine(" Opción no válida. Intente de nuevo.");
                    continue;
                }

                switch (opcion)
                {
                    case "1":
                        await BuscarLibros();
                        break;
                    case "2":
                        PrestarLibro();
                        break;
                    case "3":
                        DevolverLibro();
                        break;
                    case "4":
                        VerLibrosPrestados();
                        break;
                    case "5":
                        ListarTodosLosLibros();
                        break;
                    case "6":
                        salir = ConfirmarSalida();
                        break;
                    default:
                        Console.WriteLine(" Opción no válida. Intente de nuevo.");
                        break;
                }

                if (!salir)
                {
                    Console.WriteLine("\n──────────────────────────────────────────");
                    Console.WriteLine("Presione cualquier tecla para continuar...");
                    Console.ReadKey();
                    Console.Clear();
                    MostrarEncabezado();
                }
            }

            Console.WriteLine("\n══════════════════════════════════════════════");
            Console.WriteLine("   ¡Gracias por usar la Biblioteca UCE!");
            Console.WriteLine("══════════════════════════════════════════════");
            Console.ResetColor();
        }

        static void MostrarEncabezado()
        {
            Console.Clear();
            Console.WriteLine("══════════════════════════════════════════════");
            Console.WriteLine("      BIBLIOTECA UCE - SISTEMA DE LIBROS");
            Console.WriteLine("══════════════════════════════════════════════");
            
        }

        static void MostrarMenu()
        {
            Console.WriteLine("=== BIBLIOTECA UCE ===");
            Console.WriteLine("1. Buscar libros (async/await)");
            Console.WriteLine("2. Prestar libro");
            Console.WriteLine("3. Devolver libro");
            Console.WriteLine("4. Ver libros prestados");
            Console.WriteLine("5. Listar todos los libros");
            Console.WriteLine("6. Salir");
            Console.WriteLine("══════════════════════════════════════════════");
            Console.WriteLine("Durante búsquedas, presiona 'c' para cancelar");
        }

        static async Task BuscarLibros()
        {
            Console.Write("Ingrese término de búsqueda (título/autor/categoría): ");
            string? criterio = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(criterio))
            {
                Console.WriteLine("Debe ingresar un término de búsqueda");
                return;
            }

            busquedaEnCurso = true;
            cts = new CancellationTokenSource();

            // Tarea para monitorear cancelación
            var cancelTask = Task.Run(async () =>
            {
                while (busquedaEnCurso)
                {
                    if (Console.KeyAvailable && Console.ReadKey(true).Key == ConsoleKey.C)
                    {
                        cts.Cancel();
                        break;
                    }
                    await Task.Delay(100);
                }
            });

            try
            {
                Console.WriteLine("\n Buscando en la base de datos...");

                // Búsqueda asíncrona con posibilidad de cancelación
                var resultados = await biblioteca.BuscarLibrosAsync(criterio!, cts.Token);

                if (resultados.Any())
                {
                    Console.WriteLine($"\n ¡Encontrados {resultados.Count} libro(s)!");
                    Console.WriteLine("──────────────────────────────────────────");

                    int i = 1;
                    foreach (var libro in resultados)
                    {
                        Console.WriteLine($"{i++}. {libro}");
                    }
                }
                else
                {
                    Console.WriteLine("\n No se encontraron libros con ese criterio");
                }
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("\n Búsqueda cancelada por el usuario");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n Error: {ex.Message}");
                Console.ForegroundColor = ConsoleColor.Cyan;
            }
            finally
            {
                busquedaEnCurso = false;
            }

            await cancelTask;
        }

        static void PrestarLibro()
        {
            try
            {
                Console.Write(" Ingrese nombre de usuario: ");
                string? usuario = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(usuario))
                {
                    Console.WriteLine(" El nombre de usuario no puede estar vacío.");
                    return;
                }

                Console.Write(" Ingrese ISBN del libro: ");
                string? isbn = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(isbn))
                {
                    Console.WriteLine(" El ISBN no puede estar vacío.");
                    return;
                }

                biblioteca.PrestarLibro(usuario, isbn);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        static void DevolverLibro()
        {
            try
            {
                Console.Write(" Ingrese nombre de usuario: ");
                string? usuario = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(usuario))
                {
                    Console.WriteLine(" El nombre de usuario no puede estar vacío.");
                    return;
                }

                Console.Write(" Ingrese ISBN del libro: ");
                string? isbn = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(isbn))
                {
                    Console.WriteLine(" El ISBN no puede estar vacío.");
                    return;
                }

                biblioteca.DevolverLibro(usuario, isbn);
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        static void VerLibrosPrestados()
        {
            try
            {
                Console.Write(" Ingrese nombre de usuario: ");
                string? usuarioInput = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(usuarioInput))
                {
                    Console.WriteLine(" El nombre de usuario no puede estar vacío.");
                    return;
                }
                string usuario = usuarioInput;

                var prestamos = biblioteca.ObtenerPrestamosUsuario(usuario);

                if (prestamos.Any())
                {
                    Console.WriteLine($"\n {usuario} tiene {prestamos.Count} libro(s) prestado(s):");
                    Console.WriteLine("──────────────────────────────────────────");

                    int i = 1;
                    foreach (var prestamo in prestamos)
                    {
                        Console.WriteLine($"{i++}. {prestamo}");
                    }

                    // Mostrar estadísticas del usuario
                    int vencidos = prestamos.Count(p => p.EstaVencido());
                    if (vencidos > 0)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"\n ADVERTENCIA: {vencidos} libro(s) vencido(s)");
                        Console.ForegroundColor = ConsoleColor.Cyan;
                    }
                }
                else
                {
                    Console.WriteLine($"\n {usuario} no tiene libros prestados actualmente");
                }
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        static void ListarTodosLosLibros()
        {
            try
            {
                var libros = biblioteca.ObtenerTodosLosLibros();

                Console.WriteLine($"\n INVENTARIO COMPLETO ({libros.Count} libros)");
                Console.WriteLine("══════════════════════════════════════════════");

                // Mostrar estadísticas primero
                biblioteca.MostrarEstadisticas();

                Console.WriteLine("\n LISTA DE LIBROS:");
                Console.WriteLine("──────────────────────────────────────────");

                int i = 1;
                foreach (var libro in libros)
                {
                    Console.WriteLine($"{i++}. {libro}");
                }

                // Mostrar sugerencias de búsqueda
                Console.WriteLine("\n SUGERENCIAS:");
                Console.WriteLine("   • Buscar 'Harry' para ver Harry Potter");
                Console.WriteLine("   • Buscar 'Fantasía' para ver libros de fantasía");
                Console.WriteLine("   • Buscar '1984' para ver el libro de Orwell");
            }
            catch (Exception ex)
            {
                MostrarError(ex);
            }
        }

        static bool ConfirmarSalida()
        {
            Console.Write("\n¿Está seguro que desea salir? (s/n): ");
            string? respuesta = Console.ReadLine();
            respuesta = respuesta?.ToLower();

            if (respuesta == "s" || respuesta == "si")
            {
                Console.WriteLine("\n Guardando datos...");
                Thread.Sleep(1000);
                return true;
            }
            return false;
        }

        static void CancelarBusqueda()
        {
            if (busquedaEnCurso)
            {
                cts.Cancel();
                Console.WriteLine("\n Cancelando búsqueda...");
            }
        }

        static void MostrarError(Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;

            if (ex is LibroNoDisponibleException)
                Console.WriteLine($"\n {ex.Message}");
            else if (ex is LibroNoEncontradoException)
                Console.WriteLine($"\n {ex.Message}");
            else if (ex is UsuarioSuspendidoException)
                Console.WriteLine($"\n {ex.Message}");
            else if (ex is ArgumentException)
                Console.WriteLine($"\n {ex.Message}");
            else
                Console.WriteLine($"\n Error inesperado: {ex.Message}");

            Console.ForegroundColor = ConsoleColor.Cyan;
        }
    }
}
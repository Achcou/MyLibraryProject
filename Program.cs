using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

#region Exceptions
public class DocumentNonTrouveException : Exception
{
    public DocumentNonTrouveException(string message) : base(message) { }
}
#endregion

#region Modèle POO
public abstract class Document
{
    public Guid Id { get; private set; }
    public string Titre { get; private set; }
    public string Auteur { get; private set; }
    public int Annee { get; private set; }

    protected Document(Guid id, string titre, string auteur, int annee)
    {
        Id = id;
        Titre = titre ?? throw new ArgumentNullException(nameof(titre));
        Auteur = auteur ?? throw new ArgumentNullException(nameof(auteur));
        Annee = annee;
    }

    public abstract void AfficherDetails();
    public abstract string ToCsv();

    public static Document FromCsv(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            throw new FormatException("Ligne vide.");

        var parts = line.Split(';');
        if (parts.Length < 5)
            throw new FormatException("Format CSV invalide.");

        var type = parts[0].Trim();
        var id = Guid.Parse(parts[1].Trim());
        var titre = parts[2].Trim();
        var auteur = parts[3].Trim();
        if (!int.TryParse(parts[4].Trim(), out int annee))
            throw new FormatException("Année invalide.");

        return type.ToLower() switch
        {
            "livre" => CreateLivre(parts, id, titre, auteur, annee),
            "magazine" => CreateMagazine(parts, id, titre, auteur, annee),
            "documentpdf" => CreateDocumentPdf(parts, id, titre, auteur, annee),
            _ => throw new FormatException($"Type inconnu : {type}")
        };
    }

    private static Livre CreateLivre(string[] p, Guid id, string t, string a, int y)
        => p.Length < 6 || !int.TryParse(p[5].Trim(), out int pages) || pages <= 0
            ? throw new FormatException("Nombre de pages invalide.")
            : new Livre(id, t, a, y, pages);

    private static Magazine CreateMagazine(string[] p, Guid id, string t, string a, int y)
        => p.Length < 6 || !int.TryParse(p[5].Trim(), out int num) || num <= 0
            ? throw new FormatException("Numéro invalide.")
            : new Magazine(id, t, a, y, num);

    private static DocumentPDF CreateDocumentPdf(string[] p, Guid id, string t, string a, int y)
        => p.Length < 6 || !double.TryParse(p[5].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double size) || size <= 0
            ? throw new FormatException("Taille PDF invalide.")
            : new DocumentPDF(id, t, a, y, size);
}

public class Livre : Document
{
    public int NombrePages { get; private set; }
    public Livre(Guid id, string titre, string auteur, int annee, int nombrePages)
        : base(id, titre, auteur, annee) => NombrePages = nombrePages > 0 ? nombrePages : throw new ArgumentException("Pages > 0");

    public override void AfficherDetails()
    {
        Console.WriteLine($"[ID: {Id}] Livre      │ {Titre} - {Auteur} ({Annee}) - {NombrePages} pages");
    }

    public override string ToCsv() => $"Livre;{Id};{Titre};{Auteur};{Annee};{NombrePages}";
}

public class Magazine : Document
{
    public int Numero { get; private set; }
    public Magazine(Guid id, string titre, string auteur, int annee, int numero)
        : base(id, titre, auteur, annee) => Numero = numero > 0 ? numero : throw new ArgumentException("Numéro > 0");

    public override void AfficherDetails()
    {
        Console.WriteLine($"[ID: {Id}] Magazine   │ {Titre} - {Auteur} ({Annee}) - N° {Numero}");
    }

    public override string ToCsv() => $"Magazine;{Id};{Titre};{Auteur};{Annee};{Numero}";
}

public class DocumentPDF : Document
{
    public double TailleEnMo { get; private set; }
    public DocumentPDF(Guid id, string titre, string auteur, int annee, double tailleEnMo)
        : base(id, titre, auteur, annee) => TailleEnMo = Math.Round(tailleEnMo, 2);

    public override void AfficherDetails()
    {
        Console.WriteLine($"[ID: {Id}] PDF        │ {Titre} - {Auteur} ({Annee}) - {TailleEnMo} Mo");
    }

    public override string ToCsv() => $"DocumentPDF;{Id};{Titre};{Auteur};{Annee};{TailleEnMo.ToString(CultureInfo.InvariantCulture)}";
}
#endregion

#region Bibliothèque
public class Bibliotheque
{
    private readonly List<Document> _documents = new();

    public void AjouterDocument(Document d) => _documents.Add(d);

    public void SupprimerDocument(Guid id)
    {
        var doc = _documents.FirstOrDefault(d => d.Id == id);
        if (doc == null) throw new DocumentNonTrouveException($"Document {id} non trouvé.");
        _documents.Remove(doc);
    }

    public List<Document> Rechercher(string motCle) =>
        string.IsNullOrWhiteSpace(motCle)
            ? new List<Document>()
            : _documents.Where(d =>
                d.Titre.Contains(motCle, StringComparison.OrdinalIgnoreCase) ||
                d.Auteur.Contains(motCle, StringComparison.OrdinalIgnoreCase)).ToList();

    public void AfficherTous()
    {
        if (!_documents.Any())
        {
            Console.WriteLine("Aucun document dans la bibliothèque.");
            return;
        }
        Console.WriteLine(new string('-', 80));
        foreach (var doc in _documents)
            doc.AfficherDetails();
        Console.WriteLine(new string('-', 80));
    }

    public void Sauvegarder(string chemin)
    {
        try
        {
            File.WriteAllLines(chemin, _documents.Select(d => d.ToCsv()));
            Console.WriteLine($"Sauvegardé dans {chemin}");
        }
        catch (Exception ex) { Console.WriteLine($"Erreur sauvegarde : {ex.Message}"); }
    }

    public void Charger(string chemin)
    {
        if (!File.Exists(chemin)) { Console.WriteLine("Fichier introuvable."); return; }

        int ok = 0, erreur = 0;
        _documents.Clear();

        foreach (var line in File.ReadAllLines(chemin))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try { _documents.Add(Document.FromCsv(line)); ok++; }
            catch { Console.WriteLine($"Ligne ignorée : {line}"); erreur++; }
        }

        Console.WriteLine($"Chargé : {ok} documents ({erreur} erreurs)");
    }
}
#endregion

#region Programme principal
public static class Program
{
    public static void Main()
    {
        var bib = new Bibliotheque();
        Console.WriteLine("=== Gestion de Bibliothèque ===\n");

        while (true)
        {
            Console.WriteLine("1. Ajouter un document");
            Console.WriteLine("2. Afficher tous les documents (avec ID)");
            Console.WriteLine("3. Rechercher");
            Console.WriteLine("4. Supprimer un document");
            Console.WriteLine("5. Sauvegarder");
            Console.WriteLine("6. Charger");
            Console.WriteLine("7. Quitter");
            Console.Write("\nVotre choix : ");

            switch (Console.ReadLine()?.Trim() ?? "")
            {
                case "1": Ajouter(bib); break;
                case "2": bib.AfficherTous(); break;
                case "3": Rechercher(bib); break;
                case "4": Supprimer(bib); break;
                case "5": Sauvegarder(bib); break;
                case "6": Charger(bib); break;
                case "7": Console.WriteLine("Au revoir !"); return;
                default: Console.WriteLine("Choix invalide."); break;
            }

            Console.WriteLine("\nAppuyez sur une touche pour continuer...");
            Console.ReadKey();
            Console.Clear();
        }
    }

    static void Ajouter(Bibliotheque b)
    {
        Console.Write("Titre : "); var titre = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(titre)) { Console.WriteLine("Titre obligatoire."); return; }

        Console.Write("Auteur : "); var auteur = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(auteur)) { Console.WriteLine("Auteur obligatoire."); return; }

        Console.Write("Année : ");
        if (!int.TryParse(Console.ReadLine(), out int annee) || annee < 0) { Console.WriteLine("Année invalide."); return; }

        Console.WriteLine("Type : 1) Livre  2) Magazine  3) PDF");
        if (!int.TryParse(Console.ReadLine(), out int type) || type < 1 || type > 3) { Console.WriteLine("Type invalide."); return; }

        Document doc = type switch
        {
            1 => new Livre(Guid.NewGuid(), titre, auteur, annee, SaisieInt("Nombre de pages")),
            2 => new Magazine(Guid.NewGuid(), titre, auteur, annee, SaisieInt("Numéro")),
            3 => new DocumentPDF(Guid.NewGuid(), titre, auteur, annee, SaisieDouble("Taille en Mo")),
            _ => null
        };

        b.AjouterDocument(doc!);
        Console.WriteLine("Document ajouté !");
    }

    static int SaisieInt(string message)
    {
        while (true)
        {
            Console.Write($"{message} : ");
            if (int.TryParse(Console.ReadLine(), out int v) && v > 0) return v;
            Console.WriteLine("Valeur positive requise.");
        }
    }

    static double SaisieDouble(string message)
    {
        while (true)
        {
            Console.Write($"{message} : ");
            if (double.TryParse(Console.ReadLine(), NumberStyles.Any, CultureInfo.InvariantCulture, out double v) && v > 0) return v;
            Console.WriteLine("Valeur positive requise.");
        }
    }

    static void Rechercher(Bibliotheque b)
    {
        Console.Write("Mot-clé : ");
        var results = b.Rechercher(Console.ReadLine());
        if (!results.Any()) Console.WriteLine("Aucun résultat.");
        else results.ForEach(d => d.AfficherDetails());
    }

    static void Supprimer(Bibliotheque b)
    {
        Console.Write("ID du document à supprimer : ");
        if (Guid.TryParse(Console.ReadLine()?.Trim(), out Guid id))
        {
            try { b.SupprimerDocument(id); Console.WriteLine("Supprimé !"); }
            catch (DocumentNonTrouveException) { Console.WriteLine("Document non trouvé."); }
        }
        else Console.WriteLine("ID invalide.");
    }

    static void Sauvegarder(Bibliotheque b)
    {
        Console.Write("Fichier de sauvegarde (ex: biblio.txt) : ");
        var fichier = Console.ReadLine()?.Trim();
        if (!string.IsNullOrWhiteSpace(fichier)) b.Sauvegarder(fichier);
    }

    static void Charger(Bibliotheque b)
    {
        Console.Write("Fichier à charger : ");
        var fichier = Console.ReadLine()?.Trim();
        if (!string.IsNullOrWhiteSpace(fichier)) b.Charger(fichier);
    }
}
#endregion
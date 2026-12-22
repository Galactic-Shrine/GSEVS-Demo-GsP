/**
 * Copyright © 2017-2026, Galactic-Shrine - All Rights Reserved.
 * Copyright © 2017-2026, Galactic-Shrine - Tous droits réservés.
 * 
 * Mozilla Public License 2.0 / Licence Publique Mozilla 2.0
 *
 * This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
 * If a copy of the MPL was not distributed with this file, You can obtain one at https://mozilla.org/MPL/2.0/.
 * Modifications to this file must be shared under the same Mozilla Public License, v. 2.0.
 *
 * Cette Forme de Code Source est soumise aux termes de la Licence Publique Mozilla, version 2.0.
 * Si une copie de la MPL ne vous a pas été distribuée avec ce fichier, vous pouvez en obtenir une à l'adresse suivante : https://mozilla.org/MPL/2.0/.
 * Les modifications apportées à ce fichier doivent être partagées sous la même Licence Publique Mozilla, v. 2.0.
 **/

using System;
using System.IO;
using System.Text;

using GalacticShrine.Configuration.GsP;
using GalacticShrine.GsP.Configuration;
using GalacticShrine.Enumeration.Compression;
using GalacticShrine.Enumeration.GsP;
using GalacticShrine.Enumeration.Securite;
using GalacticShrine.Stockage.GsP;

using GsPFacade = GalacticShrine.GsP.GsP;

namespace GalacticShrine.Demo.GsP.Exemples {

	/**
	 * <summary>
	 *   [FR] Démonstrations officielles d'utilisation du format GsP.
	 *   [EN] Official usage demonstrations for the GsP format.
	 * </summary>
	 **/
	internal static class Program {

		private const string Createur = "Galactic-Shrine";
		private const string MotDePasseDemo = "Mot-De-Passe-Demo-GsP";

		private static readonly Encoding EncodageUtf8SansBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

		private static string RepertoireTravail => Path.Combine(Directory.GetCurrentDirectory(), "Sortie", "GsP.Exemples");
		private static string RepertoireSources => Path.Combine(RepertoireTravail, "Sources");
		private static string RepertoirePaquets => Path.Combine(RepertoireTravail, "Paquets");
		private static string RepertoireExtractions => Path.Combine(RepertoireTravail, "Extractions");

		private static void Main() {

			Console.OutputEncoding = Encoding.UTF8;

			PreparateurDemo.Recreer(RepertoireTravail);
			PreparateurDemo.CreerSources(RepertoireSources, EncodageUtf8SansBom);
			Directory.CreateDirectory(RepertoirePaquets);
			Directory.CreateDirectory(RepertoireExtractions);

			Console.WriteLine("=== Galactic-Shrine — Exemples GsP ===");
			Console.WriteLine($"Dossier de travail : {RepertoireTravail}");
			Console.WriteLine();

			ExemplePaquetStandard();
			ExempleLectureStreaming();
			ExemplePaquetChiffre();
			ExempleVerificationComplete();

			Console.WriteLine();
			Console.WriteLine("Démonstrations terminées.");
		}

		private static void ExemplePaquetStandard() {

			Console.WriteLine("[1] Création d'un paquet V2 avec compression, signature globale et manifestes.");

			string CheminPaquet = Path.Combine(RepertoirePaquets, "GsP.Exemple.Standard.GsP");

			Parametres Parametres = GsPFacade.CreerParametresAvecManifeste(
				Version: "1.0.0",
				Type: "Demo",
				Description: "Paquet de démonstration GsP standard."
			);

			Parametres.Version = VersionPack.V2;
			Parametres.Compression.Utiliser(Algorithmes.Deflate);
			Parametres.SignatureGlobale.EstActive = true;
			Parametres.SignatureGlobale.Mode = SignatureGlobaleMode.Hash;
			Parametres.SignatureGlobale.Algorithme = Hachage.SHA256;
			Parametres.Streaming.EstActif = true;
			Parametres.Manifeste.Nom = "GsP.Exemple.Standard";
			Parametres.Manifeste.Auteur = Createur;
			Parametres.Manifeste.Metadonnees["Canal"] = "Demo";
			Parametres.Manifeste.Metadonnees["Format"] = "GsP";

			using GsPFacade Paquet = new(Parametres);
			Paquet.Progression += AfficherProgression;

			Paquet.AjouterDossier(RepertoireSources);

			using ManifesteGsPEnGsCTemporaire ManifesteGsC = ManifesteGsPEnGsC.AjouterAuPaquetDepuisParametres(
				Paquet: Paquet,
				NomDuPaquet: "GsP.Exemple.Standard",
				Createur: Createur
			);

			Paquet.Enregistrer(CheminPaquet, "GsP.Exemple.Standard", Createur);

			Console.WriteLine($"    Paquet créé : {CheminPaquet}");

			using GsPFacade Lecture = new();
			Lecture.Ouvrir(CheminPaquet);

			Console.WriteLine("    Entrées :");
			foreach((string NomInterne, long TailleOriginale, long TailleCompressee) in Lecture.Lister()) {

				Console.WriteLine($"    - {NomInterne} | original={TailleOriginale} | stocké={TailleCompressee}");
			}

			if(Lecture.ContientManifeste()) {

				ManifesteGsP Manifeste = Lecture.LireManifeste();
				Console.WriteLine($"    Manifeste JSON : {Manifeste.Nom} {Manifeste.Version} ({Manifeste.Type})");
			}

			if(ManifesteGsPEnGsC.Contient(Lecture)) {

				ManifesteGsP ManifesteGsCRelu = ManifesteGsPEnGsC.LireDepuisPaquet(Lecture);
				Console.WriteLine($"    Manifeste GsC  : {ManifesteGsCRelu.Nom} {ManifesteGsCRelu.Version} ({ManifesteGsCRelu.Type})");
			}

			string RepertoireExtraction = Path.Combine(RepertoireExtractions, "Standard");
			Lecture.ExtraireVers(RepertoireExtraction);
			Console.WriteLine($"    Extraction : {RepertoireExtraction}");
			Console.WriteLine();
		}

		private static void ExempleLectureStreaming() {

			Console.WriteLine("[2] Lecture streaming d'un fichier interne.");

			string CheminPaquet = Path.Combine(RepertoirePaquets, "GsP.Exemple.Standard.GsP");
			string CheminCopie = Path.Combine(RepertoireExtractions, "README.streaming.txt");

			using GsPFacade Paquet = new(GsPFacade.CreerParametresAvecStreaming());
			Paquet.Progression += AfficherProgressionStreaming;
			Paquet.Ouvrir(CheminPaquet);

			using FileStream Destination = File.Create(CheminCopie);
			Paquet.CopierDans("Docs/README.txt", Destination);

			Console.WriteLine($"    Copie streaming : {CheminCopie}");
			Console.WriteLine();
		}

		private static void ExemplePaquetChiffre() {

			Console.WriteLine("[3] Création et lecture d'un paquet chiffré par mot de passe.");

			string CheminPaquet = Path.Combine(RepertoirePaquets, "GsP.Exemple.Chiffre.GsP");
			string CheminSource = Path.Combine(RepertoireSources, "Secret", "message.txt");

			Parametres Parametres = GsPFacade.CreerParametresAvecCryptageMotDePasse(MotDePasseDemo, CryptageMode.AesGcm);
			Parametres.Compression.Utiliser(Algorithmes.Brotli);
			Parametres.Manifeste.Utiliser("1.0.0", "DemoSecurisee", "Paquet GsP chiffré de démonstration.");
			Parametres.Manifeste.Nom = "GsP.Exemple.Chiffre";
			Parametres.Manifeste.Auteur = Createur;

			using(GsPFacade Paquet = new(Parametres)) {

				Paquet
					.AjouterFichier(CheminSource, "Secret/message.txt")
					.Enregistrer(CheminPaquet, "GsP.Exemple.Chiffre", Createur);
			}

			using(GsPFacade Lecture = new(Parametres)) {

				Lecture.Ouvrir(CheminPaquet);
				string Message = Lecture.LireTexte("Secret/message.txt", EncodageUtf8SansBom).Trim();
				Console.WriteLine($"    Message relu : {Message}");
			}

			Console.WriteLine($"    Paquet chiffré : {CheminPaquet}");
			Console.WriteLine();
		}

		private static void ExempleVerificationComplete() {

			Console.WriteLine("[4] Vérification complète / audit du paquet.");

			string CheminPaquet = Path.Combine(RepertoirePaquets, "GsP.Exemple.Standard.GsP");
			ResultatVerificationGsP Resultat = GsPFacade.Verifier(CheminPaquet);

			Console.WriteLine($"    Valide          : {Resultat.EstValide}");
			Console.WriteLine($"    Version détectée: {Resultat.VersionDetectee}");
			Console.WriteLine($"    Entrées         : {Resultat.NombreEntrees}");

			if(!Resultat.EstValide) {

				foreach(AnomalieGsP Anomalie in Resultat.Anomalies) {

					Console.WriteLine($"    - {Anomalie.Code} : {Anomalie.Message}");
				}
			}

			Console.WriteLine();
		}

		private static void AfficherProgression(object? Objet, Evenements.GsP.ProgressionEventArgs Evenement) {

			if(!Evenement.EstLieAUnFichier)
				return;

			Console.WriteLine($"    Progression : {Evenement.NomDuFichier} | total={Evenement.PourcentageTotal:0.00}% | fichier={Evenement.PourcentageFichier:0.00}%");
		}

		private static void AfficherProgressionStreaming(object? Objet, Evenements.GsP.ProgressionEventArgs Evenement) {

			if(Evenement.PossedeProgressionPreciseEnOctets) {

				Console.WriteLine($"    Streaming : {Evenement.NomDuFichier} | {Evenement.OctetsTraites}/{Evenement.OctetsTotaux} octets | {Evenement.PourcentageFichier:0.00}%");
			}
		}
	}

	/**
	 * <summary>
	 *   [FR] Prépare les fichiers sources utilisés par les démonstrations GsP.
	 *   [EN] Prepares the source files used by the GsP demonstrations.
	 * </summary>
	 **/
	internal static class PreparateurDemo {

		public static void Recreer(string Repertoire) {

			if(Directory.Exists(Repertoire))
				Directory.Delete(Repertoire, recursive: true);

			Directory.CreateDirectory(Repertoire);
		}

		public static void CreerSources(string RepertoireSources, Encoding Encodage) {

			Directory.CreateDirectory(Path.Combine(RepertoireSources, "Docs"));
			Directory.CreateDirectory(Path.Combine(RepertoireSources, "Config"));
			Directory.CreateDirectory(Path.Combine(RepertoireSources, "Secret"));

			File.WriteAllText(
				Path.Combine(RepertoireSources, "Docs", "README.txt"),
				"README généré pour les exemples GsP.\nCe fichier sert à tester la lecture, l'extraction et le streaming.\n",
				Encodage
			);

			File.WriteAllText(
				Path.Combine(RepertoireSources, "Config", "app.GsC"),
				"<{Application}>\nNom ~> \"GsP.Exemples\";\nVersion ~> \"1.0.0\";\nType ~> \"Demo\";\n",
				Encodage
			);

			File.WriteAllText(
				Path.Combine(RepertoireSources, "Secret", "message.txt"),
				"Message confidentiel de démonstration GsP.",
				Encodage
			);
		}
	}
}

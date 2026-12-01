// Ajustement de la photo de profil dans le navigateur : la personne déplace et agrandit l'image, puis seul le carré
// choisi est envoyé au serveur, qui le valide et le réduit comme tout autre fichier.
const COTE_EXPORT = 512;
const PIXELS_MAXIMUM = 40_000_000;
// Le zoom s'arrête quand le carré choisi mesure ce nombre de pixels de l'image d'origine.
const COTE_MINIMAL = 128;
const ZOOM_MAXIMUM = 8;
// Déplacement fait par une touche fléchée, en proportion du carré affiché.
const PAS_CLAVIER = 0.05;

export function creer(zoneChoix, canevas, curseur) {
    canevas.width = COTE_EXPORT;
    canevas.height = COTE_EXPORT;

    const contexte = canevas.getContext("2d");
    const abandon = new AbortController();
    const ecoute = { signal: abandon.signal };

    let image = null;
    let zoom = 1;
    // Centre du carré choisi, en pixels de l'image d'origine.
    let x = 0;
    let y = 0;
    let glissement = null;

    const cote = () => Math.min(image.width, image.height) / zoom;

    const borner = (valeur, minimum, maximum) => Math.min(Math.max(valeur, minimum), maximum);

    function dessiner() {
        const taille = cote();
        x = borner(x, taille / 2, image.width - taille / 2);
        y = borner(y, taille / 2, image.height - taille / 2);

        contexte.clearRect(0, 0, COTE_EXPORT, COTE_EXPORT);
        contexte.imageSmoothingQuality = "high";
        contexte.drawImage(image, x - taille / 2, y - taille / 2, taille, taille, 0, 0, COTE_EXPORT, COTE_EXPORT);
    }

    // Déplace l'image d'une distance exprimée en pixels de l'écran : elle suit le pointeur.
    function deplacer(horizontal, vertical) {
        const echelle = cote() / canevas.clientWidth;
        x -= horizontal * echelle;
        y -= vertical * echelle;
        dessiner();
    }

    function agrandir(valeur) {
        zoom = borner(valeur, 1, Number(curseur.max));
        curseur.value = zoom;
        dessiner();
    }

    canevas.addEventListener("pointerdown", evenement => {
        if (!image) {
            return;
        }

        canevas.setPointerCapture(evenement.pointerId);
        glissement = { pointeur: evenement.pointerId, x: evenement.clientX, y: evenement.clientY };
    }, ecoute);

    canevas.addEventListener("pointermove", evenement => {
        if (!image || glissement?.pointeur !== evenement.pointerId) {
            return;
        }

        deplacer(evenement.clientX - glissement.x, evenement.clientY - glissement.y);
        glissement.x = evenement.clientX;
        glissement.y = evenement.clientY;
    }, ecoute);

    for (const fin of ["pointerup", "pointercancel"]) {
        canevas.addEventListener(fin, () => glissement = null, ecoute);
    }

    canevas.addEventListener("wheel", evenement => {
        if (!image) {
            return;
        }

        evenement.preventDefault();
        agrandir(zoom * Math.exp(-evenement.deltaY * 0.0015));
    }, { signal: abandon.signal, passive: false });

    canevas.addEventListener("keydown", evenement => {
        if (!image) {
            return;
        }

        const pas = canevas.clientWidth * PAS_CLAVIER;
        const actions = {
            ArrowLeft: () => deplacer(-pas, 0),
            ArrowRight: () => deplacer(pas, 0),
            ArrowUp: () => deplacer(0, -pas),
            ArrowDown: () => deplacer(0, pas),
            "+": () => agrandir(zoom * 1.1),
            "-": () => agrandir(zoom / 1.1),
        };

        if (actions[evenement.key]) {
            evenement.preventDefault();
            actions[evenement.key]();
        }
    }, ecoute);

    curseur.addEventListener("input", () => {
        if (image) {
            agrandir(Number(curseur.value));
        }
    }, ecoute);

    function fermer() {
        image?.close();
        image = null;
        glissement = null;
    }

    // Charge l'image à ajuster et répond « prete », « illisible » ou « trop-grande ».
    async function charger(source) {
        fermer();

        let lue;

        try {
            // L'orientation inscrite dans le fichier par l'appareil photo est appliquée par le navigateur.
            lue = await createImageBitmap(source);
        } catch {
            return "illisible";
        }

        if (lue.width * lue.height > PIXELS_MAXIMUM) {
            lue.close();
            return "trop-grande";
        }

        image = lue;
        x = image.width / 2;
        y = image.height / 2;
        curseur.max = borner(Math.min(image.width, image.height) / COTE_MINIMAL, 1, ZOOM_MAXIMUM);
        curseur.disabled = Number(curseur.max) === 1;
        agrandir(1);

        return "prete";
    }

    return {
        // Fichier choisi dans la fenêtre.
        async ouvrir() {
            const champ = [...zoneChoix.querySelectorAll("input[type=file]")].findLast(c => c.files.length > 0);

            return champ ? charger(champ.files[0]) : "illisible";
        },

        // Image envoyée par le serveur, par exemple la photo d'un fournisseur.
        async ouvrirContenu(flux) {
            return charger(new Blob([await flux.arrayBuffer()]));
        },

        // Le carré affiché, tel qu'il sera envoyé.
        exporter() {
            return new Promise((resoudre, rejeter) => canevas.toBlob(
                resultat => resultat ? resoudre(resultat) : rejeter(new Error("Image impossible à produire.")),
                "image/png"));
        },

        fermer,

        detruire() {
            abandon.abort();
            fermer();
        },
    };
}

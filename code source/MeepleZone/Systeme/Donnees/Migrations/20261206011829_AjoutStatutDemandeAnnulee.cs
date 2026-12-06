using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MeepleZone.Systeme.Donnees.Migrations
{
    /// <inheritdoc />
    public partial class AjoutStatutDemandeAnnulee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_demande_amitie_demandeur_id_courriel_destinataire",
                table: "demande_amitie");

            migrationBuilder.DropIndex(
                name: "ix_demande_amitie_demandeur_id_destinataire_id",
                table: "demande_amitie");

            migrationBuilder.DropCheckConstraint(
                name: "ck_demande_amitie_statut",
                table: "demande_amitie");

            migrationBuilder.CreateIndex(
                name: "ix_demande_amitie_demandeur_id_courriel_destinataire",
                table: "demande_amitie",
                columns: new[] { "demandeur_id", "courriel_destinataire" },
                unique: true,
                filter: "statut <> 'annulee'");

            migrationBuilder.CreateIndex(
                name: "ix_demande_amitie_demandeur_id_destinataire_id",
                table: "demande_amitie",
                columns: new[] { "demandeur_id", "destinataire_id" },
                unique: true,
                filter: "statut <> 'annulee'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_demande_amitie_statut",
                table: "demande_amitie",
                sql: "statut IN ('en_attente', 'ignoree', 'rejetee', 'annulee')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_demande_amitie_demandeur_id_courriel_destinataire",
                table: "demande_amitie");

            migrationBuilder.DropIndex(
                name: "ix_demande_amitie_demandeur_id_destinataire_id",
                table: "demande_amitie");

            migrationBuilder.DropCheckConstraint(
                name: "ck_demande_amitie_statut",
                table: "demande_amitie");

            migrationBuilder.CreateIndex(
                name: "ix_demande_amitie_demandeur_id_courriel_destinataire",
                table: "demande_amitie",
                columns: new[] { "demandeur_id", "courriel_destinataire" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_demande_amitie_demandeur_id_destinataire_id",
                table: "demande_amitie",
                columns: new[] { "demandeur_id", "destinataire_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_demande_amitie_statut",
                table: "demande_amitie",
                sql: "statut IN ('en_attente', 'ignoree', 'rejetee')");
        }
    }
}

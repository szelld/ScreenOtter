using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ConfigurationEngine.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Kézzel írt sorrend (docs/configuration_engine/characters.md, "Migráció"): a meglévő adat nem vész el.
            // 1. A karakterek: Mangó (1), Kagyló (2), Kagyló v1 (3).
            migrationBuilder.CreateTable(
                name: "Character",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Folder = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Character", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Character",
                columns: new[] { "Id", "Folder", "Name" },
                values: new object[,]
                {
                    { 1, "characters/mango", "Mangó" },
                    { 2, "characters/kagylo", "Kagyló" },
                    { 3, "characters/kagylo_v1", "Kagyló v1" }
                });

            // 2. A meglévő mozgási animációk az 1-es karakterhez (aktív), a meglévő akciók Kagylóhoz kerülnek.
            migrationBuilder.DropPrimaryKey(
                name: "PK_MovementAnimation",
                table: "MovementAnimation");

            migrationBuilder.AddColumn<int>(
                name: "CharacterId",
                table: "MovementAnimation",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ActiveCharacterId",
                table: "CharacterSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "CharacterId",
                table: "CharacterAction",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddPrimaryKey(
                name: "PK_MovementAnimation",
                table: "MovementAnimation",
                columns: new[] { "CharacterId", "MovementState" });

            // 3. A képek a karakterenkénti mappákba költöztek: csak a régi előtagot cseréljük (a felhasználó által
            //    módosított útvonalak is az új helyre mutassanak), és a "Kagyló v2 – " nevek "Kagyló – "-ra rövidülnek.
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/kagylo/' || replace(substr(Path, 22), '\\', '/') WHERE substr(Path, 1, 21) = 'characters/kagylo/v2/';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/kagylo/' || replace(substr(Path, 22), '\\', '/') WHERE substr(Path, 1, 21) = 'characters\\kagylo\\v2\\';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/kagylo_v1/' || replace(substr(Path, 22), '\\', '/') WHERE substr(Path, 1, 21) = 'characters/kagylo/v1/';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/kagylo_v1/' || replace(substr(Path, 22), '\\', '/') WHERE substr(Path, 1, 21) = 'characters\\kagylo\\v1\\';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/mango/' || replace(substr(Path, 10), '\\', '/') WHERE substr(Path, 1, 9) = 'movement/';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/mango/' || replace(substr(Path, 10), '\\', '/') WHERE substr(Path, 1, 9) = 'movement\\';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/mango/overlays/' || replace(substr(Path, 10), '\\', '/') WHERE substr(Path, 1, 9) = 'overlays/';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/mango/overlays/' || replace(substr(Path, 10), '\\', '/') WHERE substr(Path, 1, 9) = 'overlays\\';");
            migrationBuilder.Sql("UPDATE AnimationSource SET Name = 'Kagyló – ' || substr(Name, 13) WHERE substr(Name, 1, 12) = 'Kagyló v2 – ' AND NOT EXISTS (SELECT 1 FROM AnimationSource b WHERE b.Name = 'Kagyló – ' || substr(AnimationSource.Name, 13));");

            // A teljes útvonalak (pl. a repó assets mappájából tallózott források) régi mappanevei is.
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '/assets/characters/kagylo/v2/', '/assets/characters/kagylo/') WHERE instr(lower(Path), lower('/assets/characters/kagylo/v2/')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '\\assets\\characters\\kagylo\\v2\\', '\\assets\\characters\\kagylo\\') WHERE instr(lower(Path), lower('\\assets\\characters\\kagylo\\v2\\')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '/assets/characters/kagylo/v1/', '/assets/characters/kagylo_v1/') WHERE instr(lower(Path), lower('/assets/characters/kagylo/v1/')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '\\assets\\characters\\kagylo\\v1\\', '\\assets\\characters\\kagylo_v1\\') WHERE instr(lower(Path), lower('\\assets\\characters\\kagylo\\v1\\')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '/assets/movement/', '/assets/characters/mango/') WHERE instr(lower(Path), lower('/assets/movement/')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '\\assets\\movement\\', '\\assets\\characters\\mango\\') WHERE instr(lower(Path), lower('\\assets\\movement\\')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '/assets/overlays/', '/assets/characters/mango/overlays/') WHERE instr(lower(Path), lower('/assets/overlays/')) > 0;");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = replace(Path, '\\assets\\overlays\\', '\\assets\\characters\\mango\\overlays\\') WHERE instr(lower(Path), lower('\\assets\\overlays\\')) > 0;");

            migrationBuilder.CreateIndex(
                name: "IX_CharacterSettings_ActiveCharacterId",
                table: "CharacterSettings",
                column: "ActiveCharacterId");

            migrationBuilder.CreateIndex(
                name: "IX_CharacterAction_CharacterId",
                table: "CharacterAction",
                column: "CharacterId");

            migrationBuilder.AddForeignKey(
                name: "FK_CharacterAction_Character_CharacterId",
                table: "CharacterAction",
                column: "CharacterId",
                principalTable: "Character",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CharacterSettings_Character_ActiveCharacterId",
                table: "CharacterSettings",
                column: "ActiveCharacterId",
                principalTable: "Character",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovementAnimation_Character_CharacterId",
                table: "MovementAnimation",
                column: "CharacterId",
                principalTable: "Character",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CharacterAction_Character_CharacterId",
                table: "CharacterAction");

            migrationBuilder.DropForeignKey(
                name: "FK_CharacterSettings_Character_ActiveCharacterId",
                table: "CharacterSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_MovementAnimation_Character_CharacterId",
                table: "MovementAnimation");

            migrationBuilder.DropTable(
                name: "Character");

            migrationBuilder.DropPrimaryKey(
                name: "PK_MovementAnimation",
                table: "MovementAnimation");

            migrationBuilder.DropIndex(
                name: "IX_CharacterSettings_ActiveCharacterId",
                table: "CharacterSettings");

            migrationBuilder.DropIndex(
                name: "IX_CharacterAction_CharacterId",
                table: "CharacterAction");

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 1, "Dragging" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 1, "Falling" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 1, "Idle" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 1, "Walking" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 2, "Dragging" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 2, "Falling" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 2, "Idle" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 2, "Walking" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 3, "Dragging" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 3, "Falling" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 3, "Idle" });

            migrationBuilder.DeleteData(
                table: "MovementAnimation",
                keyColumns: new[] { "CharacterId", "MovementState" },
                keyColumnTypes: new[] { "INTEGER", "TEXT" },
                keyValues: new object[] { 3, "Walking" });

            migrationBuilder.DropColumn(
                name: "CharacterId",
                table: "MovementAnimation");

            migrationBuilder.DropColumn(
                name: "ActiveCharacterId",
                table: "CharacterSettings");

            migrationBuilder.DropColumn(
                name: "CharacterId",
                table: "CharacterAction");

            migrationBuilder.AddPrimaryKey(
                name: "PK_MovementAnimation",
                table: "MovementAnimation",
                column: "MovementState");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 1,
                column: "Path",
                value: "movement/idle");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 2,
                column: "Path",
                value: "movement/walking");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 3,
                column: "Path",
                value: "movement/falling");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 4,
                column: "Path",
                value: "movement/dragging");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 5,
                column: "Path",
                value: "overlays/kis_tuz");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 6,
                column: "Path",
                value: "overlays/nagy_tuz");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 7,
                column: "Path",
                value: "overlays/halosapka");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 8,
                column: "Path",
                value: "overlays/zzz");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 9,
                column: "Path",
                value: "overlays/lemerulo");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 10,
                column: "Path",
                value: "overlays/unatkozas");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 11,
                column: "Path",
                value: "overlays/ablakkaosz");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 12,
                column: "Path",
                value: "overlays/floppytorony");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 13,
                column: "Path",
                value: "overlays/bananhejak");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 14,
                column: "Path",
                value: "overlays/cetlik");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 101,
                column: "Path",
                value: "characters/kagylo/v1/idle");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 102,
                column: "Path",
                value: "characters/kagylo/v1/walking");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 103,
                column: "Path",
                value: "characters/kagylo/v1/falling");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 104,
                column: "Path",
                value: "characters/kagylo/v1/dragging");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 105,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Idle", "characters/kagylo/v2/idle" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 106,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Walking", "characters/kagylo/v2/walking" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 107,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Falling", "characters/kagylo/v2/falling" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 108,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Dragging", "characters/kagylo/v2/dragging" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 114,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Elejtés", "characters/kagylo/v2/actions/elejt" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 115,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Megrémül", "characters/kagylo/v2/actions/megremul" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 116,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Rohan", "characters/kagylo/v2/actions/rohan" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 117,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Szomorú", "characters/kagylo/v2/actions/szomoru" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 118,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Felveszi", "characters/kagylo/v2/actions/felvesz" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 119,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Kagyló a földön", "characters/kagylo/v2/actions/kagylo_foldon" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 120,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Idle kagyló nélkül", "characters/kagylo/v2/actions/ures_idle" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 121,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Walking kagyló nélkül", "characters/kagylo/v2/actions/ures_walking" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 122,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Falling kagyló nélkül", "characters/kagylo/v2/actions/ures_falling" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 123,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Dragging kagyló nélkül", "characters/kagylo/v2/actions/ures_dragging" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 124,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Medence elő", "characters/kagylo/v2/actions/medence_elo" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 125,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Úszik", "characters/kagylo/v2/actions/medence_uszik" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 126,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Medence el", "characters/kagylo/v2/actions/medence_el" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 127,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Napozás eleje", "characters/kagylo/v2/actions/napozas_elo" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 128,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Napozik", "characters/kagylo/v2/actions/napozas" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 129,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Napozás vége", "characters/kagylo/v2/actions/napozas_el" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 130,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Függőágy eleje", "characters/kagylo/v2/actions/fuggoagy_elo" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 131,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Hintázik", "characters/kagylo/v2/actions/fuggoagy" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 132,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Függőágy vége", "characters/kagylo/v2/actions/fuggoagy_el" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 133,
                column: "Path",
                value: "characters/kagylo/v2/actions/palma_bal");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 134,
                column: "Path",
                value: "characters/kagylo/v2/actions/palma_jobb");

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 135,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Ugrás (guggol)", "characters/kagylo/v2/actions/ugras_elo" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 136,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Ugrás (repül)", "characters/kagylo/v2/actions/ugras" });

            migrationBuilder.UpdateData(
                table: "AnimationSource",
                keyColumn: "Id",
                keyValue: 137,
                columns: new[] { "Name", "Path" },
                values: new object[] { "Kagyló v2 – Ugrás (landol)", "characters/kagylo/v2/actions/ugras_le" });

            migrationBuilder.InsertData(
                table: "MovementAnimation",
                columns: new[] { "MovementState", "AnimationSourceId", "FramesPerSecond" },
                values: new object[,]
                {
                    { "Dragging", 4, 10.0 },
                    { "Falling", 3, 10.0 },
                    { "Idle", 1, 10.0 },
                    { "Walking", 2, 10.0 }
                });
        }
    }
}

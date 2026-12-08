using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ConfigurationEngine.Storage.Migrations
{
    /// <inheritdoc />
    public partial class SeedCharacterMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A karakterek mozgási animációi, ha a forrásuk megvan (külön migrációban, mert az AddCharacters új elsődleges
            // kulcsát az EF Core SQLite-on a migráció végén, táblaátépítéssel hozza létre; addig a régi kulcs miatt ezek a sorok
            // ütköznének). A meglévő (az 1-es karakterhez került) sorok maradnak.
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 1, 'Idle', 1, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 1);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 1, 'Walking', 2, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 2);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 1, 'Falling', 3, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 3);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 1, 'Dragging', 4, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 4);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 2, 'Idle', 105, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 105);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 2, 'Walking', 106, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 106);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 2, 'Falling', 107, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 107);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 2, 'Dragging', 108, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 108);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 3, 'Idle', 101, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 101);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 3, 'Walking', 102, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 102);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 3, 'Falling', 103, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 103);");
            migrationBuilder.Sql("INSERT OR IGNORE INTO MovementAnimation (CharacterId, MovementState, AnimationSourceId, FramesPerSecond) SELECT 3, 'Dragging', 104, 10.0 WHERE EXISTS (SELECT 1 FROM AnimationSource WHERE Id = 104);");
            // Ha az 1-es karakter (Mangó) mozgása a vidra képeire mutat (a szállított „Alap – …” forrásokat átállították),
            // valójában a vidrát használták: Kagyló lesz az aktív karakter (az ő akciói futnak), és az „Alap – …” források
            // visszakapják Mangó képeit.
            migrationBuilder.Sql("UPDATE CharacterSettings SET ActiveCharacterId = 2 WHERE EXISTS (SELECT 1 FROM Character WHERE Id = 2) AND EXISTS (SELECT 1 FROM MovementAnimation m JOIN AnimationSource s ON s.Id = m.AnimationSourceId WHERE m.CharacterId = 1 AND m.MovementState = 'Idle' AND instr(lower(replace(s.Path, '\\', '/')), 'characters/kagylo/') > 0);");
            migrationBuilder.Sql("UPDATE AnimationSource SET Path = 'characters/mango/' || lower(substr(Name, 8)) WHERE Id IN (1, 2, 3, 4) AND substr(Name, 1, 7) = 'Alap – ' AND instr(lower(replace(Path, '\\', '/')), 'characters/kagylo/') > 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

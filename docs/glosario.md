# Glosario (lenguaje ubicuo)

| Término | Definición | En el código | No usar |
|---|---|---|---|
| Colaborador | Persona con nombre, email y país a la que se asignan turnos | `Colaborador` | empleado, usuario, trabajador |
| Turno | Franja de trabajo de un colaborador: fecha, hora de inicio y hora de fin, en hora local; si la de fin es anterior a la de inicio, termina al día siguiente | `Turno` | jornada, horario, `Shift` |
| Solape | Dos turnos del mismo colaborador que comparten tiempo; está prohibido. Los contiguos (uno termina cuando empieza el otro) no se solapan | `SeSolapaCon` | conflicto, choque, `Overlap` |
| Festivo | Día no laborable en el país de un colaborador | `Festivo` | feriado, vacaciones, `Holiday` |
| Coincidencia con festivo | Un turno coincide con un festivo del país de su colaborador cuando ocupa alguna hora de ese día | `CoincideCon` | match |
| País | País del colaborador; determina sus festivos | `Pais` | nacionalidad, región |
| Importación | Alta de turnos desde un archivo `.xlsx`, validada fila a fila | `ImportacionDeTurnos` | carga masiva, `Upload` |
| Fila de importación | Datos de un turno leídos de una fila del archivo, todavía sin validar | `FilaDeImportacion` | registro, línea, `Row` |
| Informe de importación | Filas importadas y filas fallidas con el motivo de cada error | `InformeDeImportacion` | resultado, log |
| Exportación | Descarga en Excel de los turnos de un rango de fechas | `ExportacionDeTurnos` | reporte, `Download` |
| Fila de exportación | Datos de un turno tal como se escriben en una fila del archivo exportado | `FilaDeExportacion` | registro, línea, `Row` |
| Listado de turnos | Los turnos, cada uno con la indicación de si coincide con un festivo | `ListadoDeTurnos` | consulta, `List` |
| Rango de fechas | Las fechas inicial y final, ambas incluidas, que delimitan una exportación | `RangoDeFechas` | periodo, intervalo |

Los casos límite de estos términos se deciden en [las ambigüedades](requirements.md#ambigüedades).

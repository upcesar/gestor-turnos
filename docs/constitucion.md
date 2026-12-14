# Constitución del proyecto

Reglas obligatorias para planificar, codificar, probar y entregar. Si un plan o una skill las
contradice, manda la constitución.

| Versión | Fecha y hora | Estado | Descripción corta |
|---|---|---|---|
| 1.0 | 2026-12-12 15:10 | Borrador | Constitución inicial |
| 1.1 | 2026-12-12 15:50 | Borrador | Separación de conceptos |
| 1.2 | 2026-12-13 17:44 | Borrador | Result (ADR 000009) |
| 1.3 | 2026-12-13 22:07 | Borrador | Fronteras (ADR 000016) |
| 1.4 | 2026-12-13 23:58 | Borrador | Boy scout (ADR 000019) |
| 1.5 | 2026-12-14 01:56 | Borrador | Cobertura (ADR 000026) |
| 1.6 | 2026-12-14 05:04 | Aprobado | Aprobación (ADR 000030) |
| 1.7 | 2026-12-14 05:12 | Requiere cambios | Exclusiones, nombres y enmiendas |
| 1.8 | 2026-12-14 05:13 | Borrador | Notas aplicadas (ADR 000032) |
| 1.9 | 2026-12-14 05:13 | Requiere cambios | Excepciones silenciadas |
| 2.0 | 2026-12-14 05:14 | Borrador | Nota aplicada (ADR 000033) |
| 2.1 | 2026-12-14 05:14 | Aprobado | Aprobación (ADR 000034) |

## 1. Alcance y plazo

- Se construye lo que piden [los requisitos](requirements.md), con una dedicación de 6 a 8 horas.
- Un alcance recortado y explicado vale más que uno grande. Lo que se deja fuera se anota en el README.

## 2. Principios, en orden estricto

Ante un conflicto gana el de número menor.

1. **YAGNI:** no se construye nada que ningún requisito actual, ni petición aprobada en un plan, pida.
2. **KISS:** entre dos soluciones que cumplen, la más simple de leer y de cambiar en directo.
3. **SOLID:** guía el diseño orientado a objetos de lo que sí se construye. No justifica interfaces ni
   capas «por si acaso».

Además, la **regla del boy scout**, subordinada a los tres principios: en los archivos que un plan toca, el
código queda mejor de como estaba, sin cambiar su comportamiento, sin salir del alcance del plan ni
contradecir un ADR. Lo que se vea fuera del alcance se anota, no se cambia.

## 3. Patrones

Un patrón se introduce cuando resuelve un problema presente, que el plan nombra. Una interfaz con una
sola implementación solo se justifica si aísla algo externo (por ejemplo, una API de terceros).

### 3.1 Separación de conceptos

- Cada capa tiene un motivo para cambiar: `Dominio`, las reglas del negocio y la definición de sus
  fronteras; `Aplicacion`, la orquestación; `Infra`, la base de datos, los archivos y las API externas;
  `WebApi`, la presentación por HTTP.
- `Dominio` no depende de nada. `Infra` implementa las fronteras del dominio y solo depende de él.
  `Aplicacion` solo depende de `Dominio`.
- `WebApi` depende de `Aplicacion`, puede leer los tipos del dominio que esta devuelve y nunca usa `Infra`.
- Solo la raíz de composición (`Program`, fuera de las capas) conoce `Infra`.
- El dominio es rico: las reglas y las invariantes viven en sus objetos, no en los servicios.
- Las capas son carpetas de un mismo proyecto; una prueba de arquitectura vigila las dependencias.
- En el frontend, los componentes presentan, los servicios acceden a datos y los modelos expresan el
  dominio.
- Se aplica bajo YAGNI y KISS: no se crean interfaces, DTO ni clases que ningún requisito pida.
- Los nombres de las capas (`Dominio`, `Aplicacion`, `Infra` y `WebApi`) son los de la estructura y
  quedan exceptuados de la regla de idioma del artículo 4.

## 4. Lenguaje ubicuo

- El [glosario](glosario.md) es la única fuente de los términos del negocio.
- El código expresa el término y la intención: la regla vive en el objeto al que pertenece
  (`turno.SeSolapaCon(otroTurno)`), no en comparaciones sueltas dentro de un servicio.
- Términos del negocio en español, sin tildes ni eñes; palabras técnicas en inglés
  (`TurnoRepository`, `ColaboradorController`), salvo los nombres `…Contratos` y `ErrorHttp` de `WebApi`
  ([ADR 000031](adr/2026.12.14-000031-nombres-en-webapi.md)).
- Un término nuevo se añade al glosario antes de usarlo.

## 5. Backend (.NET 9)

- API REST documentada con OpenAPI/Swagger.
- La API usa controladores, no Minimal API.
- Tipos de referencia anulables activados; el build no deja advertencias nuevas.
- E/S asíncrona con `CancellationToken`.
- Los controladores o endpoints no contienen reglas de negocio.
- Errores HTTP como `ProblemDetails`, con un mensaje en términos del negocio.

## 6. Frontend (Angular)

- Componentes standalone y formularios reactivos.
- El acceso HTTP vive en servicios, no en componentes.
- Funcional y limpio; sin trabajo de diseño visual.

## 7. Pruebas

- Pruebas unitarias para las reglas de negocio y sus casos límite; de integración para la API, la
  persistencia y la API externa (simulada en su frontera HTTP).
- Cada prueba se comenta con `// Arrange`, `// Act` y `// Assert`.
- Cambiar un comportamiento existente exige TDD: prueba en rojo, código en verde, refactor.
- El nombre de la prueba describe el comportamiento del negocio.
- Nunca se debilita, omite o borra una prueba para que la compilación pase.
- La cobertura es del 100 % en líneas y ramas, y en la interfaz también en funciones y sentencias. Se
  excluyen las migraciones, el código generado y `main.ts`; además, cada tipo de pruebas de la API deja fuera
  lo que cubre el otro, de modo que al menos uno mide cada archivo. Sin ella no se entrega ni se despliega
  ([ADR 000026](adr/2026.12.14-000026-cobertura-exigida.md)).

## 8. Errores y fallos externos

- Toda llamada externa tiene tiempo límite y un comportamiento definido cuando falla. El fallo de la
  API de festivos no puede impedir listar o guardar turnos.
- Ninguna excepción se silencia: se registra o acaba en un error que la persona ve
  ([ADR 000033](adr/2026.12.14-000033-excepciones-que-se-silencian.md)).
- Una regla de negocio incumplida se devuelve como `Result`; las excepciones son para fallos inesperados.

## 9. Decisiones

Una decisión difícil de revertir se registra en un [ADR](adr/README.md). Si hay dos enfoques válidos y
no está claro cuál seguir, se pregunta antes de decidir.

## 10. Entrega

- Commits pequeños, en español, con prefijo (`feat:`, `fix:`, `test:`, `docs:`, `chore:`).
- Sin líneas de coautoría de IA. El README sí declara el uso de IA.
- Nunca se suben secretos ni archivos `.env`.
- Nunca se hace push directo a `main`: todo entra por pull request.

## 11. Enmiendas

Enmendar sus reglas exige un ADR que explique el motivo y una fila nueva en la tabla de versiones. Las marcas
de una revisión y sus filas no las enmiendan.

## Qué cambia

<!-- 2-4 líneas en lenguaje llano -->

## Por qué

<!-- Qué problema resuelve y qué alternativas se descartaron. Si es una decisión arquitectónica, enlace al ADR. -->

## Mini auditoría de seguridad

- [ ] No añado datos reales, PDFs, bases de datos, backups, exportaciones, logs, certificados, claves, `.env` ni rutas absolutas.
- [ ] No añado nombres de bancos, clientes ni instituciones; uso fixtures sintéticos cuando aplica.
- [ ] No añado red, ejecución de shell, `Process.Start`, carga dinámica de código, P/Invoke, persistencia/autostart ni ofuscación sin justificarlo y revisarlo.
- [ ] He revisado el diff buscando puertas traseras obvias, permisos ampliados o lógica que evada las reglas de seguridad.
- [ ] Si toco workflows, scripts de seguridad o protección de rama, lo explico abajo.
- [ ] El check `pr-security` está en verde.
- [ ] Si tenía dudas sobre el nivel de seguridad o un control, lo he consultado antes de decidir.

## Excepciones justificadas

<!-- Si el escáner marca un falso positivo o una API necesaria, indica archivo, motivo y alcance mínimo -->

## Cómo se ha probado

<!-- Tests añadidos, comandos ejecutados o prueba manual -->

## Riesgos / impacto

<!-- Qué puede romperse, qué queda pendiente, qué se ha dejado fuera a propósito -->

## Checklist

- [ ] Tests que cubren el comportamiento nuevo
- [ ] Architecture tests en verde
- [ ] Eval ejecutado (si toca prompts/modelos)
- [ ] ADR escrito (si es una decisión)
- [ ] Sin secretos ni datos personales

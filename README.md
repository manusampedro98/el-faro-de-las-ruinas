# El Faro de las Ruinas

Una demo breve de plataformas y combate en 2D hecha con Unity y C#. Nace de un prototipo que desarrollé para un trabajo de FP y que retomé para convertirlo en una pequeña aventura jugable de principio a fin.

El último faro del valle se ha apagado. Cruza las ruinas, encuentra las llaves que abren el camino y enfréntate al Vigía de la Ceniza para volver a encenderlo.

[**Descargar la demo para Windows**](https://github.com/manusampedro98/el-faro-de-las-ruinas/releases/latest)

![El personaje frente a un centinela al atardecer](capturas/combate.png)

## Cómo jugar

Descarga `El-Faro-de-las-Ruinas.zip`, extrae el ZIP completo y abre `El Faro de las Ruinas.exe`.

| Control | Acción |
| --- | --- |
| A / D o flechas | Moverse |
| Espacio | Saltar |
| J o clic izquierdo | Atacar |
| Ctrl | Bloquear |
| E | Interactuar y guardar en las hogueras |
| Q | Usar una brasa curativa |
| Esc | Pausar y ajustar el sonido |

## Abrir el proyecto en Unity

1. Clona el repositorio y añade la carpeta raíz a Unity Hub.
2. Abre el proyecto con **Unity 6000.0.32f1**. Unity instalará los paquetes indicados en el proyecto.
3. Abre `Assets/Faro/El Faro.unity` y pulsa Play.

La lógica de la aventura está en `Assets/Faro/FaroAdventure.cs`, el combate final en `Assets/Faro/FaroBoss.cs` y el control del personaje en `Assets/Assets/Scripts/Player/Movimiento.cs`.

## Capturas

![El protagonista en la plataforma del puente roto](capturas/puente.png)

![Diálogo con Iria en un bocadillo sobre el personaje](capturas/dialogo.png)

## Créditos

- **Ventura Manuel Sampedro.** Proyecto de FP y desarrollo de la demo en Unity y C#.
- El caballero, los iconos, la música y parte de los efectos provienen del proyecto de FP. El Vigía, los centinelas, Iria y Nuno se desarrollaron para la demo con ayuda de ImageGen.
- [Barlow](https://github.com/jpt/barlow) y [Cinzel](https://github.com/NDISCOVER/Cinzel) se distribuyen bajo la SIL Open Font License. Los textos de licencia acompañan a la build.

Si la pruebas, me interesa saber cómo se siente el salto y si se entienden a tiempo los ataques del Vigía.

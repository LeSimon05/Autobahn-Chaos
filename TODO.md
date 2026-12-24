# Todo

- [ ] Change the car sound in Vollgas so that it matches the speed instead of being random. Right now `CarSoundController` shifts through random gears and does not know the speed.
- [ ] Change the end of the speedometer in Vollgas (now 250 km/h) to the actual maximum of a BMW G82 LCI cluster. Look up the value first. It is in `speedBarEnd` in `UIController` and drawn into `Cluster Speed.png` (`Tools/textures/cluster.py`).
- [ ] Add sounds for crashing into obstacles in Classic and Kein Tempolimit when there is enough health left to go on. Right now only the crash that ends the run has a sound (`DeathScreenController`).
- [ ] Animate the car when it crashes into an obstacle.

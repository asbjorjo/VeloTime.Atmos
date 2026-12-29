# Hardware: Raspberry Pi CM4 with sensors

What the agent was designed for: a Compute Module 4 on the Compute Module 4 IO Board, with an Adafruit BMP581 (6407)
and optionally an SHT45. Any Raspberry Pi with a 64-bit OS works the same way (Pi 3 and newer).

The first installation, in December 2026, reads both sensors on a CM4 with 64-bit Raspberry Pi OS Lite.

## Parts

- CM4 (2 GB memory and 32 GB eMMC are plenty), IO board, 12 V supply, Ethernet.
- Sensors and cables, by Adafruit product number:

  | Part | Number | |
  | --- | --- | --- |
  | BMP581 breakout, STEMMA QT | 6407 | Pressure and temperature |
  | SHT45 breakout, STEMMA QT | 5665 | Optional, humidity |
  | STEMMA QT cable, 400 mm | 5385 | Pi to the first sensor |
  | STEMMA QT cable, 100 mm | 4210 | Only with the SHT45, from sensor to sensor |
  | SparkFun Qwiic SHIM (SparkFun DEV-15794) | 4463 | With a bonnet on the header |
  | STEMMA QT to female sockets, 150 mm | 4397 | Instead of the SHIM, with nothing else on the header |

- A CR2032 battery for the IO board's clock, so that the time is right after a power cut without network.

Keep the sensors on a cable away from the Pi, out of its warm air, and out of sun and draught. Heat from the Pi shows up
directly as wrong air density.

## Wiring

**With the RFM69HCW radio bonnet.** The bonnet has no STEMMA QT connector, and its socket is soldered on and covers every
pin. A stacking header under it does not help, as its pins disappear into that socket. Use the Qwiic SHIM, a thin board
that grips the first header pins without soldering: with the power off, press it onto the header with its square pin
on pin 1, then the bonnet on top. Plug the 400 mm cable into the SHIM and the BMP581, and the 100 mm cable from the
BMP581's other connector to the SHT45.

**With nothing on the header.** Use the cable with female sockets instead of the SHIM:

| STEMMA QT wire | Signal | Header pin |
| --- | --- | --- |
| Red | 3.3 V | 1 |
| Blue | SDA | 3 (GPIO 2) |
| Yellow | SCL | 5 (GPIO 3) |
| Black | Ground | 9 |

Use 3.3 V, never 5 V. (The SHIM makes its own 3.3 V.) The I²C bus is shared by address, so these fit together:

| Device | Address |
| --- | --- |
| BMP581 | 0x47 (0x46 with the breakout's address jumper set) |
| SHT45 | 0x44 |
| Display on the RFM69HCW radio bonnet | 0x3C |

The radio itself uses SPI and other pins, and belongs to whatever program uses it. The agent never touches it.

## Operating system

1. Write Raspberry Pi OS Lite (64-bit; the images do not run on the 32-bit one) to the eMMC with Raspberry Pi's `rpiboot` tool and Imager: fit the IO board's
   "disable eMMC boot" jumper, connect its micro USB port to a computer, then remove the jumper again.
2. Add to `/boot/firmware/config.txt`, and restart:

   ```ini
   dtparam=i2c_arm=on
   dtoverlay=i2c-sensor,bmp58x,addr=0x47
   # Only with an SHT4x fitted:
   dtoverlay=i2c-sensor,sht4x
   ```

   `addr` matters: the overlay assumes 0x46, and Adafruit's board uses 0x47.
3. Install [Docker Engine](https://docs.docker.com/engine/install/debian/) with the Compose plugin.

## Check the sensors

```sh
uname -m                                  # aarch64
grep . /sys/bus/iio/devices/*/name        # bmp580
grep . /sys/class/hwmon/*/name            # sht4x, among others
cat /sys/bus/iio/devices/iio:device0/in_pressure_input   # kilopascal, about 100
cat /sys/bus/iio/devices/iio:device0/in_temp_input       # thousandths of a degree Celsius
timedatectl                               # System clock synchronized: yes
```

If a chip is missing, look at `dmesg | grep -iE 'bmp|sht|i2c'`, then the wiring and the address
(`sudo apt install i2c-tools`, `sudo modprobe i2c-dev`, `sudo i2cdetect -y 1`): `UU` is a chip its driver has taken, its
address a chip that answers but has no driver (check the overlay), and `--` one that does not answer (check the wiring).

The pressure is what the chip measures at the track, not the sea level pressure weather services give. At 100 m above
sea level it is about 12 hPa (1 200 Pa) lower.

Then the same from a container, which is how the agent sees it:

```sh
docker run --rm debian:stable-slim sh -c 'grep . /sys/bus/iio/devices/*/name'
```

Continue with [deploy/README.md](../deploy/README.md).

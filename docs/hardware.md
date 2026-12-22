# Hardware: Raspberry Pi CM4 with sensors

What the agent was designed for: a Compute Module 4 on the Compute Module 4 IO Board, with an Adafruit BMP581 (6407)
and optionally an SHT45. Any Raspberry Pi with a 64-bit OS works the same way (Pi 3 and newer).

> Not yet tried on real hardware. The driver names, overlays and units come from the Raspberry Pi kernel source
> (6.12 and 6.18). Correct this page after the first installation.

## Parts

- CM4 (2 GB memory and 32 GB eMMC are plenty), IO board, 12 V supply, Ethernet.
- BMP581 breakout. SHT45 breakout for humidity, chained to the first with a STEMMA QT cable.
- STEMMA QT to female jumper cable, to reach the header.
- With a radio bonnet on the header: a 2×20 stacking header or a GPIO splitter, so that the sensor pins stay reachable.
- A CR2032 battery for the IO board's clock, so that the time is right after a power cut without network.

Keep the sensors on a cable away from the Pi, out of its warm air, and out of sun and draught. Heat from the Pi shows up
directly as wrong air density.

## Wiring

| STEMMA QT wire | Signal | Header pin |
| --- | --- | --- |
| Red | 3.3 V | 1 |
| Blue | SDA | 3 (GPIO 2) |
| Yellow | SCL | 5 (GPIO 3) |
| Black | Ground | 9 |

Use 3.3 V, never 5 V. The I²C bus is shared by address, so these fit together:

| Device | Address |
| --- | --- |
| BMP581 | 0x47 (0x46 with the breakout's address jumper set) |
| SHT45 | 0x44 |
| Display on the RFM69HCW radio bonnet | 0x3C |

The radio itself uses SPI and other pins, and belongs to whatever program uses it. The agent never touches it.

## Operating system

1. Write Raspberry Pi OS Lite (64-bit) to the eMMC with Raspberry Pi's `rpiboot` tool and Imager: fit the IO board's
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
(`sudo apt install i2c-tools`, `i2cdetect -y 1`; a chip its driver has taken shows as `UU`).

The pressure is what the chip measures at the track, not the sea level pressure weather services give. At 100 m above
sea level it is about 12 hPa (1 200 Pa) lower.

Then the same from a container, which is how the agent sees it:

```sh
docker run --rm debian:stable-slim sh -c 'grep . /sys/bus/iio/devices/*/name'
```

Continue with [deploy/README.md](../deploy/README.md).

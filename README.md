# Social Navigation with ROS2 and Unity (Trial)

## Project Structure
There are three main parts of this project:
1. Python Workspace: Contains the algorithms for the robot and the agent.
2. ROS2 Workspace: Contains the ROS2 nodes and packages.
3. Unity Workspace: Contains the Unity scene and scripts.

## Quick Start
### Prepare Unity Environment
1. Download and install Unity Hub. In this hub, select `Add project from disk` and select the `ws_unity` folder in this repository. An automatic hint should pop up to ask you to install the Unity version (6000.3.10f1) used in this project.
2. After entering the project, select `Window > Package Manager`, then click the `+` button and select `Install package from git URL`, enter the following URL: 
```
https://github.com/Unity-Technologies/ROS-TCP-Connector.git?path=/com.unity.robotics.ros-tcp-connector
```
After completing the installation, a new menu item `Robotics` will appear. In the `Robotics > ROS Settings`, set protocol to `ROS2`. The IP address should be `127.0.0.1` and the port should be `10000` (for local connection). 

Add an Empty GameObject and name it `ROSConnection`, add a component named `ROS Connection`. Check settings such as IP address and port number. After clicking play, the ROS 2 connection mark should be visible in the top left corner of the Game view.
3. (Optional) Similar to the previous step, import the URDF package into the Unity project. In the `Package Manager`, click the `+` button and select `Install package from git URL`, enter the following URL:
```
https://github.com/Unity-Technologies/URDF-Importer.git?path=/com.unity.robotics.urdf-importer#v0.5.2
```
4. The pedestrian uses preset prefabs, which require downloading the [Starter Assets - ThirdPerson | URP](https://assetstore.unity.com/packages/p/starter-assets-thirdperson-urp-196526) from the Unity Asset Store. After importing it into the project, the prefab `Ped` is ready to use under' Assets> Agents'.
5. Go to `Assets > Scripts > Agents` and drag `PedestrianAgent.cs` and `SendPedDestination.cs` to the Ped object. Figure out how they work.
### Prepare ROS2 Environment
1. Install ROS2 (Jazzy) and the necessary dependencies:
```bash
sudo apt update
sudo apt install ros-jazzy-navigation2 ros-jazzy-nav2-bringup ros-jazzy-slam-toolbox ros-jazzy-rqt-tf-tree ros-jazzy-turtlebot3-description ros-jazzy-teleop-twist-keyboard
```
2. Go to `ws_ros`, clone the ROS TCP Endpoint repository (if it is not there), and build the ROS2 package:
```bash
cd src
git clone -b main-ros2 https://github.com/Unity-Technologies/ROS-TCP-Endpoint.git
cd ..
colcon build
```
Test the ROS2 package by running the following command:
```bash
source install/setup.bash
ros2 run ros_tcp_endpoint default_server_endpoint --ros-args -p ROS_IP:=127.0.0.1
```
It should show a message indicating that the connection is established.

## Scenes
Currently, there are two scenes: Sample and Test scenes. In the sample scene, all supported robots are added, with a pedestrian agent. In the test scene, a lab floor is added and this is the primary scene where the multiple Peds and Tiago models exist. Once running to view all the topics for example with 2 Peds is shown below.
```bash
bobmu1@W467774:~$ ros2 topic list
/cmd_vel
/odom
/parameter_events
/pedestrian/id_0/Ped
/pedestrian/id_0/Ped/speed
/pedestrian/id_1/Ped
/pedestrian/id_1/Ped/speed
/pedestrians/markers
/pedestrians/poses
/rosout
/scan
/tf
```

## Executing the position and speed on the Peds and Tiago
Each Ped generated has a speed and position topic generated automatically in the following formats respectively, "/pedestrian/id_<id_no>/Ped/speed" and "/pedestrian/id_<id_no>/Ped". Positional change is executed in the X and Y axis relatively to its current position by publishing to the relevant topic as follows. In this case Ped id:0 will moe 1.5m in the Y direction relative to its current position.
```bash
ros2 topic pub --once /pedestrian/id_0/Ped geometry_msgs/msg/Point "{x: 0.0, y: 1.5, z: 0.0}"
publisher: beginning loop
publishing #1: geometry_msgs.msg.Point(x=0.0, y=1.5, z=0.0)
```
To be able to define the Ped speed in its current direction of motion, this would be done by publishing to the relevant topic as shown below.
```bash
ros2 topic pub --once /pedestrian/id_0/Ped/speed std_msgs/msg/Float32 "{data: 1.8}"
publisher: beginning loop
publishing #1: std_msgs.msg.Float32(data=1.8)
```
The Tiago Motion is implemented by publishing to the "/cmd_vel" topic as shown below.
```bash
ros2 topic pub -r 10 /cmd_vel geometry_msgs/msg/Twist "{linear: {x: 0.2, y: 0.0, z: 0.0}, angular: {x: 0.0, y: 0.0, z: 0.0}}"
```

